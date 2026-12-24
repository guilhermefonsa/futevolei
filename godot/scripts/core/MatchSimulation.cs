using System;

namespace Ginga.Core
{
    public struct MatchStepEvents
    {
        public bool TouchOccurred;
        public TimingGrade TouchGrade;
        public int TouchPlayerId;
        public TeamSide TouchTeam;
        public bool HeroicDefense;
        public bool SharkAttackLaunched;
        public bool SpecialTriggered;
        public ArchetypeId SpecialArchetype;
        public bool DiveStarted;
        public int DivePlayerId;
        public bool NetTapeHit;
        public bool PointScored;
        public TeamSide PointWinner;
        public bool SetJustFinished;
    }

    /// <summary>
    /// Deterministic 120 Hz match simulation: movement, 3-touch rules, scoring (7 pts, cap 9),
    /// Shark Attack Meteoro + Crater, Heroic Defense (+25 Ginga), and Vertical Slice blessings.
    /// </summary>
    public sealed class MatchSimulation
    {
        public CoreConfig Config { get; }
        public PhysicsModifiers Modifiers { get; set; }
        public ArchetypesBuildsConfig BuildsConfig { get; }
        public WorldState State { get; private set; }
        public MatchStepEvents LastEvents { get; private set; }

        public MatchSimulation(CoreConfig config = null, PhysicsModifiers? modifiers = null, ArchetypesBuildsConfig buildsConfig = null)
        {
            Config = config ?? new CoreConfig();
            Modifiers = modifiers ?? PhysicsModifiers.Default;
            BuildsConfig = buildsConfig ?? ArchetypesBuildsConfig.CreateDefault();
            State = CreateInitialState();
        }

        public WorldState CreateInitialState()
        {
            var s = new WorldState
            {
                ServingTeam = TeamSide.Left,
                Ball = new BallState
                {
                    Position = new Vec3(-6.0f, 0f, 1.2f),
                    Velocity = Vec3.Zero,
                    Phase = BallPhase.ServeReady,
                    LastTouchPlayerId = -1,
                    LastTouchTick = -1000,
                    RemainingExtraBouncesLeft = Math.Min(Modifiers.ExtraSandBounceCount, Config.MaxExtraSandBouncePerSet),
                    RemainingExtraBouncesRight = 0
                }
            };

            s.Players[0] = new PlayerState { PlayerId = 0, Team = TeamSide.Left, Archetype = ArchetypeId.MalandroOrla, Position = new Vec2(-4.5f, -1.5f) };
            s.Players[1] = new PlayerState { PlayerId = 1, Team = TeamSide.Left, Archetype = ArchetypeId.Capoeirista, IsAI = true, Position = new Vec2(-3.5f, 1.5f) };
            s.Players[2] = new PlayerState { PlayerId = 2, Team = TeamSide.Right, Archetype = ArchetypeId.MalandroOrla, IsAI = true, Position = new Vec2(4.5f, -1.5f) };
            s.Players[3] = new PlayerState { PlayerId = 3, Team = TeamSide.Right, Archetype = ArchetypeId.Capoeirista, IsAI = true, Position = new Vec2(3.5f, 1.5f) };
            return s;
        }

        public void LoadSnapshot(WorldState snapshot)
        {
            State = snapshot.Clone();
        }

        public void LaunchServe(TeamSide server, Vec3 velocity, Vec3 spin = default)
        {
            State.Ball.Phase = BallPhase.Live;
            State.Ball.Position = new Vec3(server == TeamSide.Left ? -6.5f : 6.5f, 0f, 1.2f);
            State.Ball.Velocity = velocity;
            State.Ball.Spin = spin;
            State.Ball.TouchesOnCurrentSide = 0;
            State.Ball.PerfectTouchesInChain = 0;
            State.Ball.IsSuperSharkAttack = false;
            State.Ball.IsMagnetizedSet = false;
            State.Ball.LastTouchPlayerId = server == TeamSide.Left ? 0 : 2;
            State.Ball.LastTouchTeam = server;
            State.Ball.LastTouchTick = State.Tick;
        }

        public void Step(InputFrame[] inputs)
        {
            LastEvents = default;
            if (State.SetFinished)
                return;

            float dt = Config.DeltaTime;
            State.Tick++;

            // Hitstop freezes physics briefly for arcade impact juice
            if (State.HitstopTimerS > 0f)
            {
                State.HitstopTimerS = Math.Max(0f, State.HitstopTimerS - dt);
                return;
            }

            // Update quick ping TTLs from P1
            if (inputs[0].PingSobe) State.PingSobeTimerS = 2.5f;
            if (inputs[0].PingSolta) State.PingSoltaTimerS = 2.5f;
            State.PingSobeTimerS = Math.Max(0f, State.PingSobeTimerS - dt);
            State.PingSoltaTimerS = Math.Max(0f, State.PingSoltaTimerS - dt);

            // Decay active craters
            for (int c = 0; c < State.Craters.Length; c++)
            {
                if (State.Craters[c].RemainingDurationS > 0f)
                    State.Craters[c].RemainingDurationS = Math.Max(0f, State.Craters[c].RemainingDurationS - dt);
            }

            // Update players
            for (int i = 0; i < 4; i++)
            {
                UpdatePlayer(ref State.Players[i], inputs[i], dt);
            }

            // Step ball physics (120 Hz RK4 + swept net CCD)
            var ballResult = BallPhysics.StepRK4(ref State.Ball, Config, Modifiers);
            if (ballResult.HitNetTape)
            {
                var ev = LastEvents;
                ev.NetTapeHit = true;
                LastEvents = ev;
            }

            if (ballResult.HitGround)
            {
                if (State.Ball.IsSuperSharkAttack)
                    SpawnCrater(State.Ball.Position.XY);

                // Point goes to opposite side of where ball landed (if in bounds)
                bool inBounds = Math.Abs(State.Ball.Position.X) <= Config.CourtHalfLengthX
                             && Math.Abs(State.Ball.Position.Y) <= Config.CourtHalfWidthY;
                TeamSide pointWinner;
                if (inBounds)
                    pointWinner = ballResult.GroundSide == TeamSide.Left ? TeamSide.Right : TeamSide.Left;
                else
                    pointWinner = State.Ball.LastTouchTeam == TeamSide.Left ? TeamSide.Right : TeamSide.Left;

                AwardPoint(pointWinner);
                return;
            }

            // Process player ball touches (direct press or buffered within 120ms Input Buffer)
            for (int i = 0; i < 4; i++)
            {
                var inp = inputs[i];
                if (inp.TouchPressed || inp.AttackPressed || inp.SuperPressed || inp.DivePressed || inp.SpecialPressed
                    || State.Players[i].HasBufferedAction)
                {
                    TryProcessTouch(ref State.Players[i], inp);
                }
            }
        }

        private void UpdatePlayer(ref PlayerState p, InputFrame inp, float dt)
        {
            p.DiveCooldownS = Math.Max(0f, p.DiveCooldownS - dt);
            p.SpecialCooldownS = Math.Max(0f, p.SpecialCooldownS - dt);

            // Decay and refresh Input Buffers (120 ms)
            p.BufferedTouchTimerS = inp.TouchPressed ? Config.InputBufferS : Math.Max(0f, p.BufferedTouchTimerS - dt);
            p.BufferedAttackTimerS = inp.AttackPressed ? Config.InputBufferS : Math.Max(0f, p.BufferedAttackTimerS - dt);
            p.BufferedSuperTimerS = inp.SuperPressed ? Config.InputBufferS : Math.Max(0f, p.BufferedSuperTimerS - dt);
            p.BufferedSpecialTimerS = inp.SpecialPressed ? Config.InputBufferS : Math.Max(0f, p.BufferedSpecialTimerS - dt);

            // Update Coyote Reach timer (90 ms grace after leaving ball reach)
            float curReach = p.IsDiving ? Config.PeixinhoReach : Config.TouchReach;
            if (Vec2.Distance(p.Position, State.Ball.Position.XY) <= curReach && State.Ball.Position.Z <= 2.6f)
                p.CoyoteReachTimerS = Config.CoyoteTimeS;
            else
                p.CoyoteReachTimerS = Math.Max(0f, p.CoyoteReachTimerS - dt);

            var archDef = BuildsConfig.GetArchetype(p.Archetype);

            if (p.DiveTimerS > 0f)
            {
                p.DiveTimerS = Math.Max(0f, p.DiveTimerS - dt);
                if (p.DiveTimerS == 0f)
                {
                    float recMult = 1.0f;
                    if (p.EquippedBlessing == BlessingId.PeixinhoFoguete)
                        recMult = BuildsConfig.GetBlessing(BlessingId.PeixinhoFoguete)?.GetRecoveryReductionMult(1, 0.80f) ?? 0.80f;
                    if (p.Archetype == ArchetypeId.Capoeirista) recMult *= 0.75f;
                    p.DiveRecoveryTimerS = Config.PeixinhoRecoveryS * recMult;
                }
            }
            else if (p.DiveRecoveryTimerS > 0f)
            {
                p.DiveRecoveryTimerS = Math.Max(0f, p.DiveRecoveryTimerS - dt);
                p.Velocity = Vec2.Zero;
            }
            else
            {
                if (inp.DivePressed && p.DiveCooldownS <= 0f)
                {
                    Vec2 dir = inp.Move.Magnitude > 0.1f ? inp.Move.Normalized : new Vec2(p.Team == TeamSide.Left ? 1f : -1f, 0f);
                    p.Velocity = dir * Config.PeixinhoSpeed;
                    p.DiveTimerS = Config.PeixinhoDurationS;
                    float diveCdMult = archDef?.Modifiers.PeixinhoCooldownMult ?? (p.Archetype == ArchetypeId.Capoeirista ? 0.82f : 1.0f);
                    float cd = Config.PeixinhoCooldownS * diveCdMult;
                    p.DiveCooldownS = Math.Max(Config.PeixinhoMinCooldownS, cd);

                    var evDive = LastEvents;
                    evDive.DiveStarted = true;
                    evDive.DivePlayerId = p.PlayerId;
                    LastEvents = evDive;
                }
                else
                {
                    float archSpeedMult = archDef?.Modifiers.MoveSpeedMult ?? (p.Archetype == ArchetypeId.MalandroOrla ? 1.06f : 1.04f);
                    float speedMult = Modifiers.MoveSpeedMult * archSpeedMult;
                    // Apply crater slow if inside an active crater
                    for (int c = 0; c < State.Craters.Length; c++)
                    {
                        if (State.Craters[c].IsActive && Vec2.Distance(p.Position, State.Craters[c].Center) <= State.Craters[c].Radius)
                            speedMult *= State.Craters[c].SlowMult;
                    }
                    speedMult = Vec3.Clamp(speedMult, Config.MoveSpeedMultMin, Config.MoveSpeedMultMax);
                    float maxSpeed = Config.MoveMaxSpeed * speedMult;

                    Vec2 desired = inp.Move.Magnitude > 1f ? inp.Move.Normalized * maxSpeed : inp.Move * maxSpeed;
                    Vec2 diff = desired - p.Velocity;
                    float accel = desired.Magnitude > 0.05f ? Config.SandAccel : Config.SandDecel;
                    float maxDelta = accel * dt;
                    p.Velocity = diff.Magnitude <= maxDelta ? desired : p.Velocity + diff.Normalized * maxDelta;
                }
            }

            p.Position += p.Velocity * dt;

            // Clamp player to their own half-court (respecting vertical net at X = 0)
            float minX = p.Team == TeamSide.Left ? -Config.CourtHalfLengthX : 0.35f;
            float maxX = p.Team == TeamSide.Left ? -0.35f : Config.CourtHalfLengthX;
            p.Position.X = Vec3.Clamp(p.Position.X, minX, maxX);
            p.Position.Y = Vec3.Clamp(p.Position.Y, -Config.CourtHalfWidthY, Config.CourtHalfWidthY);
        }

        private void TryProcessTouch(ref PlayerState p, InputFrame inp)
        {
            if (State.Ball.Phase != BallPhase.Live && State.Ball.Phase != BallPhase.SpecialSuper)
                return;

            // Only touch ball on own side
            bool ballOnMySide = (p.Team == TeamSide.Left && State.Ball.Position.X <= 0.15f)
                             || (p.Team == TeamSide.Right && State.Ball.Position.X >= -0.15f);
            if (!ballOnMySide)
                return;

            bool wantSuper = inp.SuperPressed || p.BufferedSuperTimerS > 0f;
            bool wantSpecial = (inp.SpecialPressed || p.BufferedSpecialTimerS > 0f) && p.SpecialCooldownS <= 0f;
            bool wantAttack = inp.AttackPressed || p.BufferedAttackTimerS > 0f;

            var archDef = BuildsConfig.GetArchetype(p.Archetype);
            var sharkDef = BuildsConfig.DefaultSharkAttack;

            float reach = p.IsDiving ? Config.PeixinhoReach : Config.TouchReach;
            if (p.IsDiving)
            {
                float archDiveReach = archDef?.Modifiers.PeixinhoReachMult ?? (p.Archetype == ArchetypeId.Capoeirista ? 1.18f : 1.0f);
                reach *= archDiveReach;
                if (p.EquippedBlessing == BlessingId.PeixinhoFoguete)
                    reach *= BuildsConfig.GetBlessing(BlessingId.PeixinhoFoguete)?.GetReachMult(1, 1.15f) ?? 1.15f;
            }

            // Capoeirista Meia-Lua Aérea reaches higher balls (from archetypes_builds.json max_intercept_z_m, default 3.2m)
            float maxHeightZ = (wantSpecial && p.Archetype == ArchetypeId.Capoeirista)
                ? (archDef?.Special.MaxInterceptZM ?? 3.2f)
                : 2.6f;

            float distXY = Vec2.Distance(p.Position, State.Ball.Position.XY);
            bool inReach = (distXY <= reach && State.Ball.Position.Z <= maxHeightZ)
                        || (p.CoyoteReachTimerS > 0f && distXY <= reach + 0.35f && State.Ball.Position.Z <= maxHeightZ + 0.25f);
            if (!inReach)
                return;

            // Same-player consecutive touch lock (350 ms)
            int ticksSinceLast = State.Tick - State.Ball.LastTouchTick;
            int lockTicks = (Config.SamePlayerTouchLockMs * Config.FixedStepHz) / 1000;
            if (State.Ball.LastTouchPlayerId == p.PlayerId && ticksSinceLast < lockTicks)
                return;

            // Evaluate timing based on height closeness to ideal sweet spot (Z = 1.15m)
            float sweetSpotZ = (wantSpecial && p.Archetype == ArchetypeId.Capoeirista) ? 1.85f : 1.15f;
            float estDeltaMs = Math.Abs(State.Ball.Position.Z - sweetSpotZ) * 140f;
            TimingGrade grade = TimingSystem.Evaluate(estDeltaMs, Config, Modifiers.PerfectWindowMult);
            if (grade == TimingGrade.Miss)
                return;

            // Consume input buffers on successful touch
            p.BufferedTouchTimerS = 0f;
            p.BufferedAttackTimerS = 0f;
            p.BufferedSuperTimerS = 0f;
            p.BufferedSpecialTimerS = 0f;
            p.CoyoteReachTimerS = 0f;

            State.Ball.TouchesOnCurrentSide++;
            if (State.Ball.TouchesOnCurrentSide > Config.MaxTouchesPerSide)
            {
                // 4th touch fault -> opponent scores
                AwardPoint(p.Team == TeamSide.Left ? TeamSide.Right : TeamSide.Left);
                return;
            }

            // Heroic Defense check against incoming Shark Attack Meteoro
            bool heroicDefense = State.Ball.IsSuperSharkAttack
                && State.Ball.LastTouchTeam != p.Team
                && (grade == TimingGrade.Perfect || p.IsDiving);

            if (State.Ball.IsSuperSharkAttack && State.Ball.LastTouchTeam != p.Team)
            {
                // Crater still opens on impact spot even when defended (Etapa 2)
                SpawnCrater(State.Ball.Position.XY);
                State.Ball.IsSuperSharkAttack = false;
                State.Ball.Phase = BallPhase.Live;
            }

            if (grade == TimingGrade.Perfect)
                State.Ball.PerfectTouchesInChain++;
            else
                State.Ball.PerfectTouchesInChain = 0;

            bool isCombo3 = State.Ball.TouchesOnCurrentSide == 3 && State.Ball.PerfectTouchesInChain >= 3;
            int gingaGain = TimingSystem.ComputeGingaGain(
                grade, Config, isCombo3, heroicDefense, p.EquippedBlessing, State.Ball.TouchesOnCurrentSide, BuildsConfig);
            AddGinga(p.Team, gingaGain);

            // Check Shark Attack Meteoro activation (from archetypes_builds.json ginga_cost, default 100)
            int teamGinga = p.Team == TeamSide.Left ? State.GingaLeft : State.GingaRight;
            int superCost = sharkDef?.GingaCost ?? Config.GingaMax;
            bool triggerSuper = wantSuper && teamGinga >= superCost;
            bool triggerSpecial = !triggerSuper && wantSpecial;
            float dirX = p.Team == TeamSide.Left ? 1f : -1f;

            if (triggerSuper)
            {
                SetGinga(p.Team, Math.Max(0, teamGinga - superCost));
                State.Ball.IsSuperSharkAttack = true;
                State.Ball.Phase = BallPhase.SpecialSuper;
                State.HitstopTimerS = sharkDef?.HitstopS ?? Config.SharkAttackHitstopS;
                float sharkSpeedMult = sharkDef?.SpeedMult ?? Config.SharkAttackSpeedMult;
                float speed = 13.5f * sharkSpeedMult;
                State.Ball.Velocity = new Vec3(dirX * speed, inp.Move.Y * 3.5f, 4.8f);
                State.Ball.Spin = new Vec3(0f, dirX * 4f, 0f);
            }
            else if (triggerSpecial)
            {
                p.SpecialCooldownS = archDef?.Special.CooldownS ?? Config.SpecialCooldownS;
                State.HitstopTimerS = 0.060f;
                State.Ball.IsMagnetizedSet = false;

                if (p.Archetype == ArchetypeId.MalandroOrla)
                {
                    // Letra Enganosa: forte efeito Magnus lateral enganando o bloqueio/defesa
                    float curveSign = Math.Abs(inp.Move.Y) > 0.1f ? Math.Sign(inp.Move.Y) : 1f;
                    State.Ball.Velocity = new Vec3(dirX * 10.8f, -curveSign * 2.6f, 6.6f);
                    State.Ball.Spin = new Vec3(0f, 0f, curveSign * 5.8f);
                }
                else
                {
                    // Meia-Lua Aérea (Capoeirista): corte aéreo veloz e rasante
                    State.Ball.Velocity = new Vec3(dirX * 13.2f, inp.Move.Y * 3.4f, 4.6f);
                    State.Ball.Spin = new Vec3(0f, dirX * 2.5f, 0f);
                }
            }
            else if (wantAttack || State.Ball.TouchesOnCurrentSide == 3)
            {
                float speedMult = grade == TimingGrade.Perfect ? 1.15f : 1.0f;
                if (State.Ball.IsMagnetizedSet)
                    speedMult *= BuildsConfig.GetBlessing(BlessingId.LevantamentoDeLetra)?.GetThirdTouchSpeedMult(1, 1.15f) ?? 1.15f; // Levantamento de Letra bonus
                if (p.EquippedBlessing == BlessingId.ChapaVulcanica && grade == TimingGrade.Perfect)
                    speedMult *= 1.12f; // Chapa Vulcânica bonus
                State.Ball.IsMagnetizedSet = false;
                State.Ball.Velocity = new Vec3(dirX * 11.0f * speedMult, inp.Move.Y * 3.2f, 6.4f);
                float spinZ = p.Archetype == ArchetypeId.MalandroOrla ? 3.5f : 1.5f;
                State.Ball.Spin = new Vec3(0f, 0f, inp.Move.Y * spinZ);
            }
            else
            {
                // 1st or 2nd touch: controlled upward pass/set on own side
                State.Ball.IsMagnetizedSet = State.Ball.TouchesOnCurrentSide == 2 && p.EquippedBlessing == BlessingId.LevantamentoDeLetra;
                State.Ball.Velocity = new Vec3(dirX * 2.4f, inp.Move.Y * 1.8f, 7.6f);
                State.Ball.Spin = Vec3.Zero;
            }

            State.Ball.LastTouchPlayerId = p.PlayerId;
            State.Ball.LastTouchTeam = p.Team;
            State.Ball.LastTouchTick = State.Tick;

            var ev = LastEvents;
            ev.TouchOccurred = true;
            ev.TouchGrade = grade;
            ev.TouchPlayerId = p.PlayerId;
            ev.TouchTeam = p.Team;
            ev.HeroicDefense = heroicDefense;
            ev.SharkAttackLaunched = triggerSuper;
            ev.SpecialTriggered = triggerSpecial;
            ev.SpecialArchetype = p.Archetype;
            LastEvents = ev;
        }

        public void LaunchDefaultServe(TeamSide server, float aimY = 0f)
        {
            float dirX = server == TeamSide.Left ? 1f : -1f;
            LaunchServe(server, new Vec3(dirX * 9.8f, Vec3.Clamp(aimY, -1f, 1f) * 2.2f, 6.8f));
        }

        public void ApplyBlessingToTeam(TeamSide team, BlessingId blessing)
        {
            for (int i = 0; i < State.Players.Length; i++)
            {
                if (State.Players[i].Team == team)
                    State.Players[i].EquippedBlessing = blessing;
            }
        }

        public void StartNextSet(bool keepBlessings = true, bool p2IsHuman = false)
        {
            BlessingId leftBlessing = keepBlessings ? State.Players[0].EquippedBlessing : BlessingId.None;
            BlessingId rightBlessing = keepBlessings ? State.Players[2].EquippedBlessing : BlessingId.None;
            State = CreateInitialState();
            State.Players[1].IsAI = !p2IsHuman;
            ApplyBlessingToTeam(TeamSide.Left, leftBlessing);
            ApplyBlessingToTeam(TeamSide.Right, rightBlessing);
        }

        private void SpawnCrater(Vec2 center)
        {
            int slot = 0;
            float minRem = float.MaxValue;
            for (int i = 0; i < State.Craters.Length; i++)
            {
                if (!State.Craters[i].IsActive) { slot = i; break; }
                if (State.Craters[i].RemainingDurationS < minRem)
                {
                    minRem = State.Craters[i].RemainingDurationS;
                    slot = i;
                }
            }
            var sharkDef = BuildsConfig.DefaultSharkAttack;
            State.Craters[slot] = new CraterState
            {
                Center = center,
                Radius = sharkDef?.CraterRadiusM ?? Config.SharkAttackCraterRadius,
                RemainingDurationS = sharkDef?.CraterDurationS ?? Config.SharkAttackCraterDurationS,
                SlowMult = sharkDef?.CraterSlowMult ?? Config.SharkAttackCraterSlowMult
            };
        }

        private void AddGinga(TeamSide team, int amount)
        {
            if (team == TeamSide.Left)
                State.GingaLeft = Math.Min(Config.GingaMax, State.GingaLeft + amount);
            else
                State.GingaRight = Math.Min(Config.GingaMax, State.GingaRight + amount);
        }

        private void SetGinga(TeamSide team, int value)
        {
            if (team == TeamSide.Left) State.GingaLeft = value;
            else State.GingaRight = value;
        }

        public void AwardPoint(TeamSide winner)
        {
            if (winner == TeamSide.Left) State.ScoreLeft++;
            else State.ScoreRight++;

            State.ServingTeam = winner;
            State.Ball.Phase = BallPhase.ServeReady;
            State.Ball.Position = new Vec3(winner == TeamSide.Left ? -6.0f : 6.0f, 0f, 1.2f);
            State.Ball.Velocity = Vec3.Zero;
            State.Ball.IsSuperSharkAttack = false;
            State.Ball.TouchesOnCurrentSide = 0;

            int hi = Math.Max(State.ScoreLeft, State.ScoreRight);
            int lo = Math.Min(State.ScoreLeft, State.ScoreRight);

            bool reachedWin = hi >= Config.PointsToWinSet && (!Config.WinByTwo || (hi - lo) >= 2);
            bool reachedCap = hi >= Config.PointCap;

            if (reachedWin || reachedCap)
            {
                State.SetFinished = true;
                State.SetWinner = State.ScoreLeft > State.ScoreRight ? TeamSide.Left : TeamSide.Right;
            }

            var ev = LastEvents;
            ev.PointScored = true;
            ev.PointWinner = winner;
            ev.SetJustFinished = State.SetFinished;
            LastEvents = ev;
        }
    }
}


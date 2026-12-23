using System;
using System.IO;
using System.Text.Json;
using Ginga.Core;

namespace Ginga.Core.Tests
{
    internal static class Program
    {
        private static int _passed;
        private static int _failed;

        private static void Main()
        {
            Run("1. Determinism & Rollback Snapshot (120 Hz, 240 ticks)", TestDeterminismAndRollback);
            Run("2. Timing Ring Windows & Safety Cap (1.65x)", TestTimingWindowsAndCaps);
            Run("3. Net Tape Live Collision (Arcade Híbrido)", TestNetTapeLive);
            Run("4. Extra Sand Bounce (Protetor Solar FPS 1000)", TestExtraSandBounce);
            Run("5. Set Scoring (7 pts, Win-by-2, Cap 9 Golden Point)", TestSetScoring);
            Run("6. Shark Attack Meteoro + Crater + Heroic Defense (+25 Ginga)", TestSharkAttackAndHeroicDefense);
            Run("7. Partner AI Arbitration & No Autonomous Super Spending", TestPartnerAI);
            Run("8. JSON Config Files Parse Cleanly", TestJsonConfigs);
            Run("9. Deterministic Landing Prediction (Timing Ring)", TestLandingPrediction);
            Run("10. Enemy AI, Blessing Persistence & Step Events", TestEnemyAIAndBlessingLoop);
            Run("11. CoreConfigLoader Parses physics_core.json", TestCoreConfigLoader);
            Run("12. Input Buffer (120ms) & Coyote Reach (90ms)", TestInputBufferAndCoyote);
            Run("13. Archetype Specials (Letra Enganosa & Meia-Lua Aérea)", TestArchetypeSpecials);

            Console.WriteLine($"\nSummary: {_passed} passed, {_failed} failed.");
            Environment.Exit(_failed == 0 ? 0 : 1);
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Console.WriteLine($"[PASS] {name}");
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine($"[FAIL] {name}: {ex.Message}");
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        private static void TestDeterminismAndRollback()
        {
            var simA = new MatchSimulation();
            var simB = new MatchSimulation();
            simA.LaunchServe(TeamSide.Left, new Vec3(8.5f, 1.2f, 6.8f), new Vec3(0f, 0f, 2.0f));
            simB.LaunchServe(TeamSide.Left, new Vec3(8.5f, 1.2f, 6.8f), new Vec3(0f, 0f, 2.0f));

            var inputs = new InputFrame[4];
            inputs[0].Move = new Vec2(0.8f, 0.4f);

            WorldState snapshotAt60 = null;
            for (int t = 0; t < 240; t++)
            {
                if (t == 60) snapshotAt60 = simA.State.Clone();
                simA.Step(inputs);
                simB.Step(inputs);
            }

            Assert(simA.State.Ball.Equals(simB.State.Ball), "Two identical runs diverged in ball state.");
            Assert(simA.State.Players[0].Equals(simB.State.Players[0]), "Two identical runs diverged in player state.");

            // Rollback simB to tick 60 and replay 180 ticks
            simB.LoadSnapshot(snapshotAt60);
            for (int t = 60; t < 240; t++)
                simB.Step(inputs);

            Assert(simA.State.Ball.Equals(simB.State.Ball), "Rollback replay diverged from original run.");
        }

        private static void TestTimingWindowsAndCaps()
        {
            var cfg = new CoreConfig();
            Assert(TimingSystem.Evaluate(64f, cfg) == TimingGrade.Perfect, "64ms should be Perfect");
            Assert(TimingSystem.Evaluate(-65f, cfg) == TimingGrade.Perfect, "-65ms should be Perfect");
            Assert(TimingSystem.Evaluate(120f, cfg) == TimingGrade.Good, "120ms should be Good");
            Assert(TimingSystem.Evaluate(250f, cfg) == TimingGrade.Poor, "250ms should be Poor");
            Assert(TimingSystem.Evaluate(290f, cfg) == TimingGrade.Miss, "290ms should be Miss");

            // Safety cap: 3.0x multiplier must clamp to 1.65x -> max 107.25ms
            Assert(TimingSystem.Evaluate(105f, cfg, 3.0f) == TimingGrade.Perfect, "105ms under capped 1.65x should be Perfect");
            Assert(TimingSystem.Evaluate(115f, cfg, 3.0f) == TimingGrade.Good, "115ms must NOT be Perfect even with 3.0x mult");
        }

        private static void TestNetTapeLive()
        {
            var cfg = new CoreConfig();
            var ball = new BallState
            {
                Position = new Vec3(-0.04f, 0f, cfg.NetHeightZ),
                Velocity = new Vec3(8.0f, 0f, 0.2f),
                Phase = BallPhase.Live
            };
            var res = BallPhysics.StepRK4(ref ball, cfg, PhysicsModifiers.Default);
            Assert(res.HitNetTape, "Ball crossing at net height should trigger HitNetTape");
            Assert(res.CrossedNet, "Net tape deflection should stay live and cross net");
            Assert(ball.Phase == BallPhase.Live, "Ball phase must remain Live after tape contact");
            Assert(ball.RallyCrossings == 1, "RallyCrossings should increment on tape crossing");
        }

        private static void TestExtraSandBounce()
        {
            var cfg = new CoreConfig();
            var ball = new BallState
            {
                Position = new Vec3(-3.0f, 0f, cfg.BallRadius + 0.02f),
                Velocity = new Vec3(-2.0f, 0f, -6.0f),
                Phase = BallPhase.Live,
                RemainingExtraBouncesLeft = 1
            };

            var res1 = BallPhysics.StepRK4(ref ball, cfg, PhysicsModifiers.Default);
            Assert(res1.UsedExtraSandBounce, "First ground hit should consume Protetor Solar extra bounce");
            Assert(!res1.HitGround && ball.Phase == BallPhase.Live, "Ball should remain Live after extra bounce");
            Assert(ball.Velocity.Z >= 5.5f, "Ball should bounce upward into savable arc");

            // Force second ground hit
            ball.Position.Z = cfg.BallRadius + 0.01f;
            ball.Velocity.Z = -5.0f;
            var res2 = BallPhysics.StepRK4(ref ball, cfg, PhysicsModifiers.Default);
            Assert(res2.HitGround && ball.Phase == BallPhase.Dead, "Second ground hit must end the point");
        }

        private static void TestSetScoring()
        {
            var sim = new MatchSimulation();
            for (int i = 0; i < 6; i++) sim.AwardPoint(TeamSide.Left);
            for (int i = 0; i < 6; i++) sim.AwardPoint(TeamSide.Right);
            Assert(!sim.State.SetFinished, "6x6 must continue");

            sim.AwardPoint(TeamSide.Left); // 7x6
            Assert(!sim.State.SetFinished, "7x6 must continue (win-by-two)");

            sim.AwardPoint(TeamSide.Right); // 7x7
            sim.AwardPoint(TeamSide.Left);  // 8x7
            sim.AwardPoint(TeamSide.Right); // 8x8
            Assert(!sim.State.SetFinished, "8x8 must continue to Golden Point");

            sim.AwardPoint(TeamSide.Right); // 8x9 -> Cap 9 reached!
            Assert(sim.State.SetFinished && sim.State.SetWinner == TeamSide.Right, "9x8 must finish set (Point Cap 9)");
        }

        private static void TestSharkAttackAndHeroicDefense()
        {
            var sim = new MatchSimulation();
            sim.State.GingaLeft = 100;
            sim.State.Ball.Phase = BallPhase.Live;
            sim.State.Ball.Position = new Vec3(-4.4f, -1.5f, 1.15f);
            sim.State.Ball.Velocity = new Vec3(-1.0f, 0f, -1.0f);
            sim.State.Ball.LastTouchTeam = TeamSide.Right;
            sim.State.Ball.LastTouchPlayerId = 2;

            var inputs = new InputFrame[4];
            inputs[0].SuperPressed = true;
            sim.Step(inputs);

            Assert(sim.State.GingaLeft == 0, "Shark Attack Meteoro must consume 100 Ginga");
            Assert(sim.State.Ball.IsSuperSharkAttack && sim.State.Ball.Phase == BallPhase.SpecialSuper, "Ball must enter SpecialSuper");
            Assert(sim.State.HitstopTimerS > 0.15f, "Shark Attack must trigger 180ms hitstop");

            // Clear hitstop and place ball right at Right defender (Player 2) at sweet spot height
            sim.State.HitstopTimerS = 0f;
            sim.State.Ball.Position = new Vec3(4.5f, -1.5f, 1.15f);
            inputs = new InputFrame[4];
            inputs[2].TouchPressed = true;
            sim.Step(inputs);

            Assert(sim.State.Craters[0].IsActive, "Crater must open on impact spot even when defended");
            Assert(sim.State.GingaRight >= 39, $"Heroic Defense should award +25 bonus + 14 Perfect (got {sim.State.GingaRight})");
        }

        private static void TestPartnerAI()
        {
            var sim = new MatchSimulation();
            sim.State.GingaLeft = 100;
            sim.State.Ball.Phase = BallPhase.Live;
            sim.State.Ball.Position = new Vec3(-3.5f, 1.5f, 1.2f);
            sim.State.Ball.Velocity = new Vec3(-1f, 0f, -1f);
            sim.State.Ball.LastTouchPlayerId = 2;

            // Without "Solta!" ping, AI must NEVER spend Barra de Ginga
            var aiInputNoPing = PartnerAI.ComputePartnerInput(sim.State, 1, 0, sim.Config);
            Assert(!aiInputNoPing.SuperPressed, "AI Partner must NEVER spend Barra de Ginga autonomously");

            // With "Solta!" ping active and Ginga == 100, AI fires Super!
            sim.State.PingSoltaTimerS = 2.0f;
            var aiInputWithPing = PartnerAI.ComputePartnerInput(sim.State, 1, 0, sim.Config);
            Assert(aiInputWithPing.SuperPressed, "AI Partner should trigger Super when 'Solta!' ping is active and Ginga == 100");

            // Player intent arbitration: human running directly toward ball wins priority
            sim.State.Players[0].Position = new Vec2(-4.2f, 0f);
            sim.State.Players[0].Velocity = new Vec2(4.0f, 0f);
            sim.State.Players[1].Position = new Vec2(-3.2f, 2.0f);
            bool aiIntercepts = PartnerAI.ShouldAIIntercept(sim.State, sim.State.Players[1], sim.State.Players[0], new Vec2(-3.0f, 0f), sim.Config);
            Assert(!aiIntercepts, "Human moving intentionally toward ball must keep priority over AI Partner");
        }

        private static void TestJsonConfigs()
        {
            string baseDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../data/configs"));
            foreach (string file in new[] { "physics_core.json", "archetypes_builds.json" })
            {
                string fullPath = Path.Combine(baseDir, file);
                Assert(File.Exists(fullPath), $"Missing config file: {fullPath}");
                using var doc = JsonDocument.Parse(File.ReadAllText(fullPath));
                Assert(doc.RootElement.ValueKind == JsonValueKind.Object, $"{file} root must be JSON object");
            }
        }

        private static void TestLandingPrediction()
        {
            var cfg = new CoreConfig();
            var ball = new BallState
            {
                Position = new Vec3(-5.0f, -1.0f, 1.8f),
                Velocity = new Vec3(8.2f, 0.8f, 6.2f),
                Phase = BallPhase.Live
            };

            var pred = BallPhysics.PredictLanding(ball, cfg, PhysicsModifiers.Default);
            Assert(pred.Valid, "Prediction must be valid for a live ball");
            Assert(pred.TimeToGroundS > 0.5f, "Predicted flight time should be > 0.5s");

            // Step actual RK4 until ground hit and verify exact landing match (error == 0)
            BallState actual = ball;
            for (int t = 0; t < 360; t++)
            {
                var step = BallPhysics.StepRK4(ref actual, cfg, PhysicsModifiers.Default);
                if (step.HitGround) break;
            }

            float err = Vec2.Distance(pred.LandingXY, actual.Position.XY);
            Assert(err < 1e-4f, $"Predicted landing diverged from RK4 simulation by {err}");
        }

        private static void TestEnemyAIAndBlessingLoop()
        {
            var sim = new MatchSimulation();
            sim.LaunchDefaultServe(TeamSide.Left, 0f);
            Assert(sim.State.Ball.Phase == BallPhase.Live, "LaunchDefaultServe must make ball Live");

            // Move ball onto right side and verify enemy AI moves toward it
            sim.State.Ball.Position = new Vec3(4.0f, 0.5f, 1.4f);
            sim.State.Ball.Velocity = new Vec3(2.0f, 0f, -1.0f);
            var enemyInput = PartnerAI.ComputeEnemyInput(sim.State, 2, 3, sim.Config);
            Assert(enemyInput.Move.Magnitude > 0.1f || enemyInput.TouchPressed, "Enemy AI should react to ball on right side");

            // Apply blessing and start next set keeping build
            sim.ApplyBlessingToTeam(TeamSide.Left, BlessingId.ChapaVulcanica);
            sim.StartNextSet(keepBlessings: true, p2IsHuman: true);
            Assert(sim.State.Players[0].EquippedBlessing == BlessingId.ChapaVulcanica, "Blessing must persist across sets");
            Assert(!sim.State.Players[1].IsAI, "P2 should be human when p2IsHuman=true");
            Assert(sim.State.ScoreLeft == 0 && sim.State.ScoreRight == 0, "Scores must reset on StartNextSet");
        }

        private static void TestCoreConfigLoader()
        {
            string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../data/configs/physics_core.json"));
            CoreConfig loaded = CoreConfigLoader.LoadFromJson(File.ReadAllText(path));
            Assert(loaded.FixedStepHz == 120, "FixedStepHz must load as 120");
            Assert(Math.Abs(loaded.CourtHalfLengthX - 8.0f) < 1e-4f, "CourtHalfLengthX must load as 8.0m");
            Assert(Math.Abs(loaded.NetHeightZ - 2.20f) < 1e-4f, "NetHeightZ must load as 2.20m");
            Assert(Math.Abs(loaded.PerfectWindowMs - 65f) < 1e-4f, "PerfectWindowMs must load as 65ms");
            Assert(loaded.PointsToWinSet == 7 && loaded.PointCap == 9, "Scoring rules must match physics_core.json");
        }

        private static void TestInputBufferAndCoyote()
        {
            var sim = new MatchSimulation();
            sim.State.Ball.Phase = BallPhase.Live;
            sim.State.Ball.Position = new Vec3(-4.5f, -1.5f, 3.0f); // Slightly too high on press frame
            sim.State.Ball.Velocity = new Vec3(0f, 0f, -12.0f);     // Falling fast into sweet spot

            var inputs = new InputFrame[4];
            inputs[0].TouchPressed = true;
            sim.Step(inputs);
            Assert(!sim.LastEvents.TouchOccurred, "Ball at Z=3.0m should not be hit immediately");
            Assert(sim.State.Players[0].BufferedTouchTimerS > 0.05f, "Input buffer should stay armed after early press");

            // Release button and step forward 10 ticks (~83ms, within 120ms buffer)
            inputs = new InputFrame[4];
            bool hitViaBuffer = false;
            for (int t = 0; t < 15; t++)
            {
                sim.Step(inputs);
                if (sim.LastEvents.TouchOccurred)
                {
                    hitViaBuffer = true;
                    break;
                }
            }
            Assert(hitViaBuffer, "Buffered touch must execute automatically when ball enters reach within 120ms");
        }

        private static void TestArchetypeSpecials()
        {
            // 1. Malandro da Orla — Letra Enganosa (high lateral Magnus spin)
            var sim = new MatchSimulation();
            sim.State.Ball.Phase = BallPhase.Live;
            sim.State.Ball.Position = new Vec3(-4.5f, -1.5f, 1.15f);
            sim.State.Ball.Velocity = new Vec3(-1f, 0f, -1f);
            var inputs = new InputFrame[4];
            inputs[0].SpecialPressed = true;
            inputs[0].Move = new Vec2(0f, 1f);
            sim.Step(inputs);

            Assert(sim.LastEvents.SpecialTriggered && sim.LastEvents.SpecialArchetype == ArchetypeId.MalandroOrla,
                "Malandro Special (Letra Enganosa) must trigger");
            Assert(Math.Abs(sim.State.Ball.Spin.Z) >= 5.0f, "Letra Enganosa must impart strong lateral Magnus spin");
            Assert(sim.State.Players[0].SpecialCooldownS > 5.0f, "Special must enter cooldown");

            // 2. Capoeirista — Meia-Lua Aérea (hits high ball at Z = 2.9m)
            var sim2 = new MatchSimulation();
            sim2.State.Players[1].IsAI = false;
            sim2.State.Ball.Phase = BallPhase.Live;
            sim2.State.Ball.Position = new Vec3(-3.5f, 1.5f, 2.85f);
            sim2.State.Ball.Velocity = new Vec3(-1f, 0f, -1f);
            var inputs2 = new InputFrame[4];
            inputs2[1].SpecialPressed = true;
            sim2.Step(inputs2);

            Assert(sim2.LastEvents.SpecialTriggered && sim2.LastEvents.SpecialArchetype == ArchetypeId.Capoeirista,
                "Capoeirista Special (Meia-Lua Aérea) must reach high ball at Z=2.85m");
            Assert(sim2.State.Ball.Velocity.X >= 12.5f, "Meia-Lua Aérea must launch fast downward spike");
        }
    }
}



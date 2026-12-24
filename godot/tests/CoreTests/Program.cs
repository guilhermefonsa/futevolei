using System;
using System.IO;
using System.Text.Json;
using Ginga.Core;
using Ginga.Network;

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
            Run("14. StateSerializer Roundtrip & Bit-Exact Checksum", TestStateSerializer);
            Run("15. RollbackBuffer (16-frame ring) & Mid-Rally Resimulation", TestRollbackBufferResimulation);
            Run("16. Deterministic Replay Record & Verify (Erro == 0)", TestReplayRecorderAndRunner);
            Run("17. ArchetypesBuildsLoader Loads Real archetypes_builds.json", TestArchetypesBuildsLoaderValid);
            Run("18. MiniJson & ArchetypesBuildsLoader Validation & Safe Fallback", TestArchetypesBuildsLoaderValidation);
            Run("19. Runtime Integration: Loaded JSON Drives MatchSimulation & TimingSystem", TestBuildsConfigRuntimeIntegration);
            Run("20. RollbackBuffer.SaveInputs Rejects Evicted Ticks", TestRollbackBufferSaveInputsGuard);
            Run("21. NetworkPackets Roundtrip (14B InputSync, 22B w/ Checksum, Bounds)", TestNetworkPacketsRoundtrip);
            Run("22. LoopbackTransport Determinism & Reliable Never Drops", TestLoopbackTransportDeterminism);
            Run("23. E2E 2-Peer RollbackSession (Latency + Jitter -> Erro == 0)", TestRollbackSessionLatencyAndJitter);
            Run("24. E2E 2-Peer RollbackSession (Packet Loss + Reorder -> Erro == 0)", TestRollbackSessionLossAndReorder);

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

        private static void TestStateSerializer()
        {
            var sim = new MatchSimulation();
            sim.LaunchServe(TeamSide.Left, new Vec3(7.5f, -1.1f, 6.2f), new Vec3(0f, 0f, -1.5f));
            var inputs = new InputFrame[4];
            inputs[0].Move = new Vec2(0.7f, -0.3f);
            inputs[0].PingSobe = true;
            for (int t = 0; t < 20; t++)
                sim.Step(inputs);

            sim.State.Craters[0] = new CraterState { Center = new Vec2(2.5f, -0.5f), Radius = 1.6f, RemainingDurationS = 4.2f, SlowMult = 0.65f };
            sim.State.Players[0].EquippedBlessing = BlessingId.ChapaVulcanica;

            byte[] buffer = new byte[StateSerializer.SerializedSize];
            int written = StateSerializer.WriteState(sim.State, buffer);
            Assert(written == StateSerializer.SerializedSize, $"Expected {StateSerializer.SerializedSize} bytes written, got {written}");

            ulong originalHash = StateSerializer.ComputeChecksum(sim.State);
            var restored = new WorldState();
            StateSerializer.ReadState(buffer, restored);
            ulong restoredHash = StateSerializer.ComputeChecksum(restored);
            Assert(originalHash == restoredHash, $"Checksum mismatch after binary roundtrip: {originalHash:X16} vs {restoredHash:X16}");

            // InputFrame roundtrip
            var rawInput = new InputFrame
            {
                Move = new Vec2(-0.5f, 0.9f),
                TouchPressed = true,
                DivePressed = true,
                PingSolta = true
            };
            byte[] inpBuf = new byte[StateSerializer.InputFrameSizeBytes];
            StateSerializer.WriteInput(in rawInput, inpBuf);
            var decodedInput = StateSerializer.ReadInput(inpBuf);
            Assert(decodedInput.Move.Equals(rawInput.Move), "Decoded Move vector mismatch");
            Assert(decodedInput.TouchPressed && decodedInput.DivePressed && decodedInput.PingSolta, "Decoded flags mismatch");
            Assert(!decodedInput.AttackPressed && !decodedInput.SpecialPressed && !decodedInput.SuperPressed && !decodedInput.PingSobe,
                "Unexpected flags set after input decode");

            // Checksum must change when state diverges
            restored.GingaLeft += 1;
            Assert(StateSerializer.ComputeChecksum(restored) != originalHash, "Checksum must detect single-field state mutation");
        }

        private static void TestRollbackBufferResimulation()
        {
            var cfg = new CoreConfig();
            var buffer = new RollbackBuffer(16);

            // Ground-truth simulation with real remote input arriving at tick 42
            var simTruth = new MatchSimulation(cfg);
            simTruth.LaunchServe(TeamSide.Left, new Vec3(8.0f, 0.8f, 6.6f), new Vec3(0f, 0f, 1.2f));
            var simNet = new MatchSimulation(cfg);
            simNet.LoadSnapshot(simTruth.State);

            var scratch = new InputFrame[4];
            var baseInput = new InputFrame[4];
            baseInput[0].Move = new Vec2(0.5f, 0.2f);
            var correctedInput = new InputFrame[4];
            correctedInput[0].Move = new Vec2(0.5f, 0.2f);
            correctedInput[2].Move = new Vec2(-1.0f, 0.6f);
            correctedInput[2].DivePressed = true;

            for (int t = 0; t < 50; t++)
            {
                var truthInp = t == 42 ? correctedInput : baseInput;
                simTruth.Step(truthInp);

                // Network sim predicts baseInput for all ticks 0..49
                buffer.SaveState(simNet.State, baseInput);
                simNet.Step(baseInput);
            }
            buffer.SaveState(simNet.State, null);

            Assert(StateSerializer.ComputeChecksum(simNet.State) != StateSerializer.ComputeChecksum(simTruth.State),
                "Predicted run must diverge from truth after late remote input at tick 42");

            // Late packet arrives for tick 42; rollback to snapshot before tick 42 and resimulate to tick 50
            Assert(buffer.SaveInputs(42, correctedInput), "SaveInputs for tick 42 failed");
            Assert(buffer.Resimulate(simNet, 42, 50, scratch), "Resimulate(42 -> 50) failed");

            ulong truthHash = StateSerializer.ComputeChecksum(simTruth.State);
            ulong netHash = StateSerializer.ComputeChecksum(simNet.State);
            Assert(truthHash == netHash, $"Post-rollback state mismatch: net={netHash:X16}, truth={truthHash:X16}");

            // Ensure ticks evicted from the 16-frame ring buffer are rejected
            Assert(!buffer.ContainsTick(10), "Old tick 10 should have been evicted from 16-frame buffer");
        }

        private static void TestReplayRecorderAndRunner()
        {
            var cfg = new CoreConfig();
            var sim = new MatchSimulation(cfg);
            sim.LaunchServe(TeamSide.Left, new Vec3(8.2f, -0.4f, 6.5f), new Vec3(0f, 0f, 1.0f));

            var recorder = new ReplayRecorder(sim.State, checkpointIntervalTicks: 25);
            var inputs = new InputFrame[4];
            for (int t = 0; t < 180; t++)
            {
                inputs[0] = new InputFrame
                {
                    Move = new Vec2(t < 90 ? 0.6f : -0.4f, (float)Math.Sin(t * 0.1f)),
                    TouchPressed = t == 45
                };
                inputs[1] = PartnerAI.ComputePartnerInput(sim.State, 1, 0, cfg);
                inputs[2] = PartnerAI.ComputeEnemyInput(sim.State, 2, 3, cfg);
                inputs[3] = PartnerAI.ComputeEnemyInput(sim.State, 3, 2, cfg);

                sim.Step(inputs);
                recorder.RecordFrame(inputs, sim.State);
            }

            ReplayData replay = recorder.Finish(sim.State);
            bool ok = ReplayRunner.Verify(replay, cfg, out string reason);
            Assert(ok, $"Replay verification failed unexpectedly: {reason}");

            // Tamper with one frame input and verify ReplayRunner detects desync
            replay.Frames[10][0].Move = new Vec2(0.99f, -0.99f);
            bool tamperedOk = ReplayRunner.Verify(replay, cfg, out string tamperedReason);
            Assert(!tamperedOk && !string.IsNullOrEmpty(tamperedReason),
                "ReplayRunner must detect tampered input frame and report mismatch reason");
        }

        private static void TestArchetypesBuildsLoaderValid()
        {
            string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../data/configs/archetypes_builds.json"));
            string json = File.ReadAllText(path);
            var coreCfg = new CoreConfig();

            var result = ArchetypesBuildsLoader.LoadFromJson(json, coreCfg);
            Assert(!result.IsFallback, $"Expected valid load, got fallback. Errors: {string.Join("; ", result.Errors)}");
            Assert(result.Errors.Count == 0, $"Expected 0 errors, got {result.Errors.Count}");

            var malandro = result.Config.GetArchetype(ArchetypeId.MalandroOrla);
            Assert(malandro != null && malandro.Id == "malandro_orla", "Malandro archetype missing");
            Assert(Math.Abs(malandro.Modifiers.MoveSpeedMult - 1.06f) < 1e-4f, "Malandro move_speed_mult mismatch");
            Assert(Math.Abs(malandro.Special.CooldownS - 10.0f) < 1e-4f, "Malandro special cooldown_s mismatch");

            var capoeira = result.Config.GetArchetype(ArchetypeId.Capoeirista);
            Assert(capoeira != null && capoeira.Id == "capoeirista", "Capoeirista archetype missing");
            Assert(Math.Abs(capoeira.Special.MaxInterceptZM - 3.2f) < 1e-4f, "Capoeirista max_intercept_z_m mismatch");
            Assert(Math.Abs(capoeira.Special.CooldownS - 11.0f) < 1e-4f, "Capoeirista special cooldown_s mismatch");

            var shark = result.Config.DefaultSharkAttack;
            Assert(shark != null && shark.GingaCost == 100 && shark.HitstopMs == 180, "Shark Attack config mismatch");
            Assert(Math.Abs(shark.CraterRadiusM - 1.6f) < 1e-4f && Math.Abs(shark.CraterSlowMult - 0.60f) < 1e-4f, "Crater config mismatch");

            var peito = result.Config.GetBlessing(BlessingId.PeitoDeAco);
            Assert(peito != null && peito.Slot == "reception", "Peito de Aço missing");
            Assert(Math.Abs(peito.GetExtraGinga(1) - 6f) < 1e-4f && Math.Abs(peito.GetExtraGinga(3) - 15f) < 1e-4f, "Peito de Aço levels mismatch");
            Assert(Math.Abs(peito.GetExtraGinga(99) - 15f) < 1e-4f, "GetLevelValue must clamp above 3");
            Assert(Math.Abs(peito.GetExtraGinga(0) - 6f) < 1e-4f, "GetLevelValue must clamp below 1");

            Assert(result.Config.Blessings.Count == 4, "Expected 4 vertical slice blessings");
        }

        private static void TestArchetypesBuildsLoaderValidation()
        {
            string realPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../data/configs/archetypes_builds.json"));
            string realJson = File.ReadAllText(realPath);

            // 1. Malformed JSON / trailing garbage
            var rMalformed = ArchetypesBuildsLoader.LoadFromJson("{ \"archetypes\": [ ");
            Assert(rMalformed.IsFallback && rMalformed.Errors.Count > 0, "Malformed JSON must trigger fallback");

            var rTrailing = ArchetypesBuildsLoader.LoadFromJson(realJson + " 123");
            Assert(rTrailing.IsFallback && rTrailing.Errors.Count > 0, "Trailing garbage must trigger fallback");

            // 2. Excessive nesting depth
            string deepJson = new string('[', 80) + new string(']', 80);
            Assert(!MiniJson.TryParse(deepJson, out _, out string depthErr) && depthErr.Contains("depth"),
                "Excessive nesting depth must fail cleanly without stack overflow");

            // 3. Missing required section
            var rMissing = ArchetypesBuildsLoader.LoadFromJson("{\"archetypes\": []}");
            Assert(rMissing.IsFallback && rMissing.Errors.Count >= 2, "Missing/empty required sections must trigger fallback");

            // 4. Duplicate IDs
            string dupJson = realJson.Replace("\"id\": \"capoeirista\"", "\"id\": \"malandro_orla\"");
            var rDup = ArchetypesBuildsLoader.LoadFromJson(dupJson);
            Assert(rDup.IsFallback, "Duplicate archetype IDs must trigger fallback");

            // 5. Zero/negative multiplier
            string zeroMultJson = realJson.Replace("\"move_speed_mult\": 1.06", "\"move_speed_mult\": 0.0");
            var rZero = ArchetypesBuildsLoader.LoadFromJson(zeroMultJson);
            Assert(rZero.IsFallback, "Zero move_speed_mult must trigger fallback");

            // 6. Invalid blessing slot
            string badSlotJson = realJson.Replace("\"slot\": \"reception\"", "\"slot\": \"invalid_slot\"");
            var rSlot = ArchetypesBuildsLoader.LoadFromJson(badSlotJson);
            Assert(rSlot.IsFallback, "Invalid blessing slot must trigger fallback");

            // 7. Blessing array length 2 instead of 3
            string shortArrJson = realJson.Replace("[6, 10, 15]", "[6, 10]");
            var rShort = ArchetypesBuildsLoader.LoadFromJson(shortArrJson);
            Assert(rShort.IsFallback, "Blessing level array of length 2 must trigger fallback");

            // 8. Empty name string
            string emptyNameJson = realJson.Replace("\"name\": \"Malandro da Orla\"", "\"name\": \"   \"");
            var rEmptyName = ArchetypesBuildsLoader.LoadFromJson(emptyNameJson);
            Assert(rEmptyName.IsFallback, "Empty/whitespace name must trigger fallback");

            // 9. Safety cap warning (non-fatal)
            var caps = new CoreConfig { MoveSpeedMultMax = 1.10f };
            string highSpeedJson = realJson.Replace("\"move_speed_mult\": 1.06", "\"move_speed_mult\": 1.40");
            var rCap = ArchetypesBuildsLoader.LoadFromJson(highSpeedJson, caps);
            Assert(!rCap.IsFallback && rCap.Warnings.Count > 0, "Exceeding safety cap should warn and clamp, not fallback");
            Assert(Math.Abs(rCap.Config.GetArchetype("malandro_orla").Modifiers.MoveSpeedMult - 1.10f) < 1e-4f,
                "move_speed_mult must be clamped to safety cap 1.10f");
        }

        private static void TestBuildsConfigRuntimeIntegration()
        {
            string realPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../data/configs/archetypes_builds.json"));
            string customJson = File.ReadAllText(realPath)
                .Replace("\"move_speed_mult\": 1.06", "\"move_speed_mult\": 1.35")
                .Replace("\"cooldown_s\": 10.0", "\"cooldown_s\": 17.5")
                .Replace("\"max_intercept_z_m\": 3.2", "\"max_intercept_z_m\": 3.9")
                .Replace("[6, 10, 15]", "[19, 25, 30]");

            var loaded = ArchetypesBuildsLoader.LoadFromJson(customJson);
            Assert(!loaded.IsFallback, $"Custom JSON failed to load: {string.Join("; ", loaded.Errors)}");

            var cfg = new CoreConfig();
            var simCustom = new MatchSimulation(cfg, buildsConfig: loaded.Config);
            var simDefault = new MatchSimulation(cfg);

            // 1. move_speed_mult reflected in player velocity
            var moveInp = new InputFrame[4];
            moveInp[0].Move = new Vec2(1f, 0f);
            for (int t = 0; t < 40; t++)
            {
                simCustom.Step(moveInp);
                simDefault.Step(moveInp);
            }
            Assert(simCustom.State.Players[0].Velocity.X > simDefault.State.Players[0].Velocity.X + 0.5f,
                $"Custom move_speed_mult (1.35) should move faster than default (1.06): {simCustom.State.Players[0].Velocity.X} vs {simDefault.State.Players[0].Velocity.X}");

            // 2. special.cooldown_s reflected in Malandro special cooldown
            var simSpec = new MatchSimulation(cfg, buildsConfig: loaded.Config);
            simSpec.State.Ball.Phase = BallPhase.Live;
            simSpec.State.Ball.Position = new Vec3(-4.5f, -1.5f, 1.15f);
            simSpec.State.Ball.Velocity = new Vec3(-1f, 0f, -1f);
            var specInp = new InputFrame[4];
            specInp[0].SpecialPressed = true;
            simSpec.Step(specInp);
            Assert(simSpec.LastEvents.SpecialTriggered, "Special must trigger");
            Assert(Math.Abs(simSpec.State.Players[0].SpecialCooldownS - 17.5f) < 1e-3f,
                $"Expected custom cooldown 17.5s, got {simSpec.State.Players[0].SpecialCooldownS}");

            // 3. max_intercept_z_m reflected in Capoeirista Meia-Lua Aérea
            var simHigh = new MatchSimulation(cfg, buildsConfig: loaded.Config);
            simHigh.State.Players[1].IsAI = false;
            simHigh.State.Ball.Phase = BallPhase.Live;
            simHigh.State.Ball.Position = new Vec3(-3.5f, 1.5f, 3.65f);
            simHigh.State.Ball.Velocity = new Vec3(-1f, 0f, -1f);
            var highInp = new InputFrame[4];
            highInp[1].SpecialPressed = true;
            simHigh.Step(highInp);
            Assert(simHigh.LastEvents.SpecialTriggered, "Capoeirista special should hit Z=3.65m with custom max_intercept_z_m=3.9");

            // 4. extra_ginga_on_perfect_reception reflected in TimingSystem
            int gain = TimingSystem.ComputeGingaGain(
                TimingGrade.Perfect, cfg, isThirdTouchPerfectChain: false, isHeroicSuperDefense: false,
                BlessingId.PeitoDeAco, touchNumber: 1, buildsConfig: loaded.Config);
            Assert(gain == cfg.GingaPerfectGain + 19,
                $"Expected Perfect ({cfg.GingaPerfectGain}) + custom Peito de Aço (19), got {gain}");
        }

        private static void TestRollbackBufferSaveInputsGuard()
        {
            var buffer = new RollbackBuffer(4);
            var sim = new MatchSimulation();
            var inp = new InputFrame[4];

            // Save ticks 0..5 so ticks 0 and 1 are evicted from capacity-4 ring buffer
            for (int t = 0; t <= 5; t++)
            {
                inp[0].Move = new Vec2(t, 0f);
                buffer.SaveState(sim.State, inp);
                sim.Step(inp);
            }

            Assert(!buffer.ContainsTick(1), "Tick 1 must be evicted from capacity-4 buffer");
            Assert(!buffer.ContainsTick(10), "Future tick 10 must not be in buffer");

            var poison = new InputFrame[4];
            poison[0].Move = new Vec2(-999f, -999f);
            Assert(!buffer.SaveInputs(1, poison), "SaveInputs must reject evicted tick 1");
            Assert(!buffer.SaveInputs(10, poison), "SaveInputs must reject non-existent tick 10");

            // Confirm slot of tick 5 (1 % 4 == 5 % 4) was NOT overwritten!
            var read = new InputFrame[4];
            Assert(buffer.TryGetInputs(5, read), "Tick 5 must still exist in buffer");
            Assert(Math.Abs(read[0].Move.X - 5f) < 1e-4f, "Tick 5 input was corrupted by evicted tick 1 write");
        }

        private static void TestNetworkPacketsRoundtrip()
        {
            var raw = new NetworkPacket
            {
                Type = MessageType.InputSync,
                HasChecksum = false,
                PlayerSlot = 2,
                PeerId = 5,
                Tick = 12345,
                Input = new InputFrame
                {
                    Move = new Vec2(-0.75f, 0.25f),
                    TouchPressed = true,
                    SpecialPressed = true,
                    PingSobe = true
                }
            };

            byte[] buf = new byte[32];
            Assert(NetworkPackets.TryEncodeInputSync(in raw, buf, out int written), "InputSync encode failed");
            Assert(written == 14, $"Expected 14 bytes for InputSync without checksum, got {written}");

            Assert(NetworkPackets.TryDecode(buf.AsSpan(0, written), out NetworkPacket decoded), "InputSync decode failed");
            Assert(decoded.Type == MessageType.InputSync && !decoded.HasChecksum, "Decoded header mismatch");
            Assert(decoded.PlayerSlot == 2 && decoded.PeerId == 5 && decoded.Tick == 12345, "Decoded metadata mismatch");
            Assert(decoded.Input.Move.Equals(raw.Input.Move), "Decoded Input.Move mismatch");
            Assert(decoded.Input.TouchPressed && decoded.Input.SpecialPressed && decoded.Input.PingSobe, "Decoded Input flags mismatch");
            Assert(!decoded.Input.AttackPressed && !decoded.Input.DivePressed && !decoded.Input.SuperPressed && !decoded.Input.PingSolta, "Unexpected Input flags");

            // With optional checksum -> 22 bytes
            raw.HasChecksum = true;
            raw.Checksum = 0xCAFEBABEDEADBEEFUL;
            Assert(NetworkPackets.TryEncodeInputSync(in raw, buf, out written), "InputSync w/ checksum encode failed");
            Assert(written == 22, $"Expected 22 bytes for InputSync with checksum, got {written}");
            Assert(NetworkPackets.TryDecode(buf.AsSpan(0, written), out decoded), "InputSync w/ checksum decode failed");
            Assert(decoded.HasChecksum && decoded.Checksum == 0xCAFEBABEDEADBEEFUL, "Decoded checksum mismatch");

            // Bounds checks for InputSync with HasChecksum=true (before ChecksumSync overwrites buf)
            Assert(!NetworkPackets.TryDecode(buf.AsSpan(0, 14), out _), "Decode must fail when HasChecksum=true but buffer is 14 bytes");

            // ChecksumSync -> 13 bytes
            var csPkt = new NetworkPacket { Type = MessageType.ChecksumSync, PlayerSlot = 1, PeerId = 3, Tick = 777, Checksum = 0x123456789ABCDEF0UL };
            Assert(NetworkPackets.TryEncodeChecksumSync(in csPkt, buf, out written) && written == 13, "ChecksumSync encode failed");
            Assert(NetworkPackets.TryDecode(buf.AsSpan(0, written), out decoded) && decoded.Type == MessageType.ChecksumSync && decoded.Checksum == 0x123456789ABCDEF0UL,
                "ChecksumSync decode failed");

            // Bounds checks
            byte[] tiny = new byte[4];
            Assert(!NetworkPackets.TryEncodeInputSync(in raw, tiny, out _), "Encode must fail on tiny buffer");
            Assert(!NetworkPackets.TryDecode(tiny, out _), "Decode must fail on truncated packet");
        }

        private static void TestLoopbackTransportDeterminism()
        {
            static string RunTrace(int seed)
            {
                var bus = new LoopbackBus(seed);
                var profile = new LoopbackProfile
                {
                    BaseLatencyTicks = 3,
                    MaxJitterTicks = 2,
                    PacketLossProbability = 0.25f,
                    DuplicateProbability = 0.20f,
                    AllowReorder = true,
                    Seed = seed
                };
                var a = bus.CreatePeer(1, profile);
                var b = bus.CreatePeer(2, profile);
                var recv = new byte[16];
                var sb = new System.Text.StringBuilder();

                for (int t = 0; t < 40; t++)
                {
                    byte[] payload = { (byte)t };
                    a.Send(2, payload, reliable: false);
                    bus.AdvanceTick();
                    int n;
                    while ((n = b.PollReceive(recv, out int from)) > 0)
                        sb.Append($"{t}:{from}:{recv[0]}|");
                }
                return sb.ToString();
            }

            string trace1 = RunTrace(4242);
            string trace2 = RunTrace(4242);
            string traceDiff = RunTrace(9999);
            Assert(trace1 == trace2, "LoopbackBus with same seed must produce identical delivery trace");
            Assert(trace1 != traceDiff, "Different seeds should produce distinct delivery traces");

            // Reliable packets must never drop even with 100% loss probability
            var lossBus = new LoopbackBus(7);
            var lossProfile = new LoopbackProfile { BaseLatencyTicks = 1, MaxJitterTicks = 0, PacketLossProbability = 1.0f };
            var p1 = lossBus.CreatePeer(1, lossProfile);
            var p2 = lossBus.CreatePeer(2, lossProfile);
            p1.Send(2, new byte[] { 0xAA }, reliable: false);
            p1.Send(2, new byte[] { 0xBB }, reliable: true);
            lossBus.AdvanceTick();
            lossBus.AdvanceTick();
            var rBuf = new byte[8];
            int len = p2.PollReceive(rBuf, out _);
            Assert(len == 1 && rBuf[0] == 0xBB, "Reliable packet must be delivered even at 100% loss");
            Assert(p2.PollReceive(rBuf, out _) == 0, "Unreliable packet must have been dropped at 100% loss");
        }

        private static void RunRollbackConvergenceTest(LoopbackProfile profile, int totalTicks, string label)
        {
            var cfg = new CoreConfig();
            var bus = new LoopbackBus(profile.Seed);
            var tA = bus.CreatePeer(1, profile.Clone());
            var tB = bus.CreatePeer(2, profile.Clone());

            const int inputDelay = 2;
            const int pASlot = 0;
            const int pBSlot = 2;

            var simA = new MatchSimulation(cfg);
            var simB = new MatchSimulation(cfg);
            var simTruth = new MatchSimulation(cfg);

            simA.LaunchServe(TeamSide.Left, new Vec3(7.8f, 0.4f, 6.4f), new Vec3(0f, 0f, 1.0f));
            simB.LoadSnapshot(simA.State);
            simTruth.LoadSnapshot(simA.State);

            var sessionA = new RollbackSession(simA, new RollbackBuffer(16), tA, 1, pASlot, 2, pBSlot, inputDelayFrames: inputDelay, maxRollbackFrames: 10, redundantInputCount: 5);
            var sessionB = new RollbackSession(simB, new RollbackBuffer(16), tB, 2, pBSlot, 1, pASlot, inputDelayFrames: inputDelay, maxRollbackFrames: 10, redundantInputCount: 5);

            var truthInputsA = new InputFrame[totalTicks + inputDelay + 1];
            var truthInputsB = new InputFrame[totalTicks + inputDelay + 1];
            for (int t = 0; t < totalTicks; t++)
            {
                truthInputsA[t + inputDelay] = new InputFrame
                {
                    Move = new Vec2((float)Math.Sin(t * 0.15f), (float)Math.Cos(t * 0.11f)),
                    DivePressed = (t == 25 || t == 90)
                };
                truthInputsB[t + inputDelay] = new InputFrame
                {
                    Move = new Vec2((float)Math.Cos(t * 0.13f), -(float)Math.Sin(t * 0.09f)),
                    DivePressed = (t == 40 || t == 110)
                };

                sessionA.Tick(truthInputsA[t + inputDelay]);
                sessionB.Tick(truthInputsB[t + inputDelay]);

                var gt = new InputFrame[4];
                gt[pASlot] = truthInputsA[t];
                gt[pBSlot] = truthInputsB[t];
                simTruth.Step(gt);

                bus.AdvanceTick();
            }

            // Flush all late in-flight packets and converge both peers
            bus.FlushAll();
            sessionA.DrainAndRollbackIfNeeded();
            sessionB.DrainAndRollbackIfNeeded();

            ulong hashTruth = StateSerializer.ComputeChecksum(simTruth.State);
            ulong hashA = StateSerializer.ComputeChecksum(simA.State);
            ulong hashB = StateSerializer.ComputeChecksum(simB.State);

            Assert(sessionA.RollbackCount > 0 || sessionB.RollbackCount > 0,
                $"{label}: Expected at least one rollback under latency/jitter");
            Assert(hashA == hashTruth && hashB == hashTruth,
                $"{label}: Desync detected! truth={hashTruth:X16}, A={hashA:X16} (rb={sessionA.RollbackCount}), B={hashB:X16} (rb={sessionB.RollbackCount})");
        }

        private static void TestRollbackSessionLatencyAndJitter()
        {
            var profile = new LoopbackProfile
            {
                BaseLatencyTicks = 3,
                MaxJitterTicks = 2,
                PacketLossProbability = 0f,
                DuplicateProbability = 0f,
                AllowReorder = true,
                Seed = 2026
            };
            RunRollbackConvergenceTest(profile, totalTicks: 150, label: "Latency+Jitter");
        }

        private static void TestRollbackSessionLossAndReorder()
        {
            var profile = new LoopbackProfile
            {
                BaseLatencyTicks = 2,
                MaxJitterTicks = 2,
                PacketLossProbability = 0.20f,
                DuplicateProbability = 0.15f,
                AllowReorder = true,
                Seed = 7777
            };
            RunRollbackConvergenceTest(profile, totalTicks: 150, label: "Loss+Reorder");
        }
    }
}

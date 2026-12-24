using System;
using System.Collections.Generic;

namespace Ginga.Core
{
    /// <summary>
    /// Dados determinísticos de uma gravação de partida (snapshot inicial, inputs por tick e checksums).
    /// Permite testes de regressão e validação de determinismo (erro == 0) fora da engine Godot.
    /// </summary>
    public sealed class ReplayData
    {
        public byte[] InitialStateBytes { get; set; }
        public List<InputFrame[]> Frames { get; } = new List<InputFrame[]>();
        public Dictionary<int, ulong> Checkpoints { get; } = new Dictionary<int, ulong>();
        public ulong FinalChecksum { get; set; }
    }

    public sealed class ReplayRecorder
    {
        private readonly int _checkpointIntervalTicks;
        private readonly ReplayData _data = new ReplayData();

        public ReplayRecorder(WorldState initialState, int checkpointIntervalTicks = 30)
        {
            if (initialState == null)
                throw new ArgumentNullException(nameof(initialState));
            if (checkpointIntervalTicks <= 0)
                throw new ArgumentOutOfRangeException(nameof(checkpointIntervalTicks));

            _checkpointIntervalTicks = checkpointIntervalTicks;
            _data.InitialStateBytes = new byte[StateSerializer.SerializedSize];
            StateSerializer.WriteState(initialState, _data.InitialStateBytes);
            _data.Checkpoints[initialState.Tick] = StateSerializer.ComputeChecksum(initialState);
        }

        public void RecordFrame(InputFrame[] inputs, WorldState stateAfterStep)
        {
            if (inputs == null || inputs.Length < StateSerializer.MaxPlayers)
                throw new ArgumentException($"Expected {StateSerializer.MaxPlayers} input frames.", nameof(inputs));
            if (stateAfterStep == null)
                throw new ArgumentNullException(nameof(stateAfterStep));

            var copy = new InputFrame[StateSerializer.MaxPlayers];
            Array.Copy(inputs, copy, StateSerializer.MaxPlayers);
            _data.Frames.Add(copy);

            if (stateAfterStep.Tick % _checkpointIntervalTicks == 0)
                _data.Checkpoints[stateAfterStep.Tick] = StateSerializer.ComputeChecksum(stateAfterStep);
        }

        public ReplayData Finish(WorldState finalState)
        {
            if (finalState == null)
                throw new ArgumentNullException(nameof(finalState));

            _data.FinalChecksum = StateSerializer.ComputeChecksum(finalState);
            return _data;
        }
    }

    public static class ReplayRunner
    {
        public static bool Verify(ReplayData replay, CoreConfig config, out string failureReason)
        {
            if (replay == null)
            {
                failureReason = "ReplayData is null.";
                return false;
            }
            if (replay.InitialStateBytes == null || replay.InitialStateBytes.Length < StateSerializer.SerializedSize)
            {
                failureReason = "InitialStateBytes is missing or truncated.";
                return false;
            }

            var sim = new MatchSimulation(config ?? new CoreConfig());
            StateSerializer.ReadState(replay.InitialStateBytes, sim.State);

            ulong initialChecksum = StateSerializer.ComputeChecksum(sim.State);
            if (replay.Checkpoints.TryGetValue(sim.State.Tick, out ulong expectedInit) && initialChecksum != expectedInit)
            {
                failureReason = $"Initial checksum mismatch at tick {sim.State.Tick}: got {initialChecksum:X16}, expected {expectedInit:X16}.";
                return false;
            }

            for (int i = 0; i < replay.Frames.Count; i++)
            {
                sim.Step(replay.Frames[i]);
                ulong checksum = StateSerializer.ComputeChecksum(sim.State);
                if (replay.Checkpoints.TryGetValue(sim.State.Tick, out ulong expected) && checksum != expected)
                {
                    failureReason = $"Desync detected at tick {sim.State.Tick}: got {checksum:X16}, expected {expected:X16}.";
                    return false;
                }
            }

            ulong finalChecksum = StateSerializer.ComputeChecksum(sim.State);
            if (finalChecksum != replay.FinalChecksum)
            {
                failureReason = $"Final checksum mismatch at tick {sim.State.Tick}: got {finalChecksum:X16}, expected {replay.FinalChecksum:X16}.";
                return false;
            }

            failureReason = null;
            return true;
        }
    }
}

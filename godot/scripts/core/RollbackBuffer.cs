using System;

namespace Ginga.Core
{
    /// <summary>
    /// Ring buffer pré-alocado para snapshots e inputs de Rollback Netcode (16 frames padrão a 120 Hz).
    /// Opera sem alocações de heap durante a partida.
    /// </summary>
    public sealed class RollbackBuffer
    {
        public const int DefaultCapacity = 16;

        public int Capacity { get; }
        public int LatestTick { get; private set; } = -1;
        public int OldestTick => LatestTick < 0 ? -1 : Math.Max(0, LatestTick - Capacity + 1);

        private readonly WorldState[] _states;
        private readonly InputFrame[][] _inputs;
        private readonly int[] _ticks;
        private readonly ulong[] _checksums;
        private readonly bool[] _occupied;

        public RollbackBuffer(int capacity = DefaultCapacity)
        {
            if (capacity < 2)
                throw new ArgumentOutOfRangeException(nameof(capacity), "Rollback buffer capacity must be >= 2.");

            Capacity = capacity;
            _states = new WorldState[capacity];
            _inputs = new InputFrame[capacity][];
            _ticks = new int[capacity];
            _checksums = new ulong[capacity];
            _occupied = new bool[capacity];

            for (int i = 0; i < capacity; i++)
            {
                _states[i] = new WorldState();
                _inputs[i] = new InputFrame[StateSerializer.MaxPlayers];
                _ticks[i] = -1;
            }
        }

        public void Clear()
        {
            LatestTick = -1;
            for (int i = 0; i < Capacity; i++)
            {
                _ticks[i] = -1;
                _checksums[i] = 0UL;
                _occupied[i] = false;
            }
        }

        /// <summary>
        /// Salva o estado da simulação (e opcionalmente os inputs usados para chegar a ele ou avançar dele).
        /// </summary>
        public void SaveState(WorldState state, InputFrame[] inputsForTick = null)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));

            int slot = GetSlot(state.Tick);
            _states[slot].CopyFrom(state);
            _ticks[slot] = state.Tick;
            _checksums[slot] = StateSerializer.ComputeChecksum(state);
            _occupied[slot] = true;

            if (inputsForTick != null)
            {
                if (inputsForTick.Length < StateSerializer.MaxPlayers)
                    throw new ArgumentException($"Expected {StateSerializer.MaxPlayers} input frames.", nameof(inputsForTick));
                Array.Copy(inputsForTick, _inputs[slot], StateSerializer.MaxPlayers);
            }

            if (state.Tick > LatestTick)
                LatestTick = state.Tick;
        }

        public bool SaveInputs(int tick, InputFrame[] inputsForTick)
        {
            if (!ContainsTick(tick) || inputsForTick == null || inputsForTick.Length < StateSerializer.MaxPlayers)
                return false;

            int slot = GetSlot(tick);
            Array.Copy(inputsForTick, _inputs[slot], StateSerializer.MaxPlayers);
            return true;
        }

        public bool ContainsTick(int tick)
        {
            if (tick < 0)
                return false;
            int slot = GetSlot(tick);
            return _occupied[slot] && _ticks[slot] == tick;
        }

        public bool TryLoadState(int tick, WorldState target)
        {
            if (!ContainsTick(tick) || target == null)
                return false;

            int slot = GetSlot(tick);
            target.CopyFrom(_states[slot]);
            return true;
        }

        public bool TryGetInputs(int tick, InputFrame[] destination)
        {
            if (!ContainsTick(tick) || destination == null || destination.Length < StateSerializer.MaxPlayers)
                return false;

            int slot = GetSlot(tick);
            Array.Copy(_inputs[slot], destination, StateSerializer.MaxPlayers);
            return true;
        }

        public bool TryGetChecksum(int tick, out ulong checksum)
        {
            if (!ContainsTick(tick))
            {
                checksum = 0UL;
                return false;
            }

            checksum = _checksums[GetSlot(tick)];
            return true;
        }

        /// <summary>
        /// Re-simula do snapshot em <paramref name="rollbackToTick"/> (estado antes do tick corrigido)
        /// até <paramref name="targetTick"/>, atualizando o ring buffer com os novos estados e checksums.
        /// </summary>
        public bool Resimulate(MatchSimulation sim, int rollbackToTick, int targetTick, InputFrame[] scratchInputs)
        {
            if (sim == null)
                throw new ArgumentNullException(nameof(sim));
            if (scratchInputs == null || scratchInputs.Length < StateSerializer.MaxPlayers)
                throw new ArgumentException($"Expected scratchInputs length >= {StateSerializer.MaxPlayers}.", nameof(scratchInputs));
            if (rollbackToTick < 0 || targetTick < rollbackToTick)
                return false;
            if (!TryLoadState(rollbackToTick, sim.State))
                return false;

            for (int tick = rollbackToTick; tick < targetTick; tick++)
            {
                int slot = GetSlot(tick);
                Array.Copy(_inputs[slot], scratchInputs, StateSerializer.MaxPlayers);
                sim.Step(scratchInputs);
                SaveState(sim.State, null);
            }

            return true;
        }

        private int GetSlot(int tick)
        {
            int mod = tick % Capacity;
            return mod < 0 ? mod + Capacity : mod;
        }
    }
}

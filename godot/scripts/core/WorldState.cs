using System;

namespace Ginga.Core
{
    public enum TeamSide : byte
    {
        Left = 0,  // Dupla Jogadora (X < 0)
        Right = 1  // Dupla Adversária (X > 0)
    }

    public enum BallPhase : byte
    {
        ServeReady = 0,
        Live = 1,
        SpecialSuper = 2,
        Dead = 3
    }

    public enum TimingGrade : byte
    {
        Miss = 0,
        Poor = 1,
        Good = 2,
        Perfect = 3
    }

    public enum ArchetypeId : byte
    {
        MalandroOrla = 0,
        Capoeirista = 1
    }

    public enum BlessingId : byte
    {
        None = 0,
        PeitoDeAco = 1,
        LevantamentoDeLetra = 2,
        ChapaVulcanica = 3,
        PeixinhoFoguete = 4
    }

    [Serializable]
    public struct InputFrame
    {
        public Vec2 Move;
        public bool TouchPressed;
        public bool AttackPressed;
        public bool DivePressed;
        public bool SpecialPressed;
        public bool SuperPressed;
        public bool PingSobe;
        public bool PingSolta;
    }

    [Serializable]
    public struct BallState : IEquatable<BallState>
    {
        public Vec3 Position;
        public Vec3 Velocity;
        public Vec3 Spin;
        public BallPhase Phase;
        public bool IsSuperSharkAttack;
        public bool IsMagnetizedSet;
        public int TouchesOnCurrentSide;
        public int PerfectTouchesInChain;
        public int LastTouchPlayerId;
        public int LastTouchTick;
        public TeamSide LastTouchTeam;
        public int RallyCrossings;
        public int RemainingExtraBouncesLeft;
        public int RemainingExtraBouncesRight;

        public bool Equals(BallState other)
        {
            return Position.Equals(other.Position)
                && Velocity.Equals(other.Velocity)
                && Spin.Equals(other.Spin)
                && Phase == other.Phase
                && IsSuperSharkAttack == other.IsSuperSharkAttack
                && TouchesOnCurrentSide == other.TouchesOnCurrentSide
                && LastTouchPlayerId == other.LastTouchPlayerId
                && RallyCrossings == other.RallyCrossings;
        }
    }

    [Serializable]
    public struct PlayerState : IEquatable<PlayerState>
    {
        public int PlayerId;
        public TeamSide Team;
        public ArchetypeId Archetype;
        public bool IsAI;
        public Vec2 Position;
        public Vec2 Velocity;
        public float DiveTimerS;
        public float DiveRecoveryTimerS;
        public float DiveCooldownS;
        public float SpecialCooldownS;
        public float BufferedTouchTimerS;
        public float BufferedAttackTimerS;
        public float BufferedSuperTimerS;
        public float BufferedSpecialTimerS;
        public float CoyoteReachTimerS;
        public BlessingId EquippedBlessing;

        public bool IsDiving => DiveTimerS > 0f;
        public bool IsRecovering => DiveRecoveryTimerS > 0f;
        public bool HasBufferedAction =>
            BufferedTouchTimerS > 0f || BufferedAttackTimerS > 0f || BufferedSuperTimerS > 0f || BufferedSpecialTimerS > 0f;

        public bool Equals(PlayerState other)
        {
            return PlayerId == other.PlayerId
                && Position.Equals(other.Position)
                && Velocity.Equals(other.Velocity)
                && DiveTimerS.Equals(other.DiveTimerS)
                && DiveCooldownS.Equals(other.DiveCooldownS);
        }
    }

    [Serializable]
    public struct CraterState
    {
        public Vec2 Center;
        public float Radius;
        public float RemainingDurationS;
        public float SlowMult;

        public bool IsActive => RemainingDurationS > 0f;
    }

    [Serializable]
    public sealed class WorldState
    {
        public int Tick;
        public float HitstopTimerS;
        public BallState Ball;
        public PlayerState[] Players = new PlayerState[4];
        public CraterState[] Craters = new CraterState[4];

        public int ScoreLeft;
        public int ScoreRight;
        public int GingaLeft;
        public int GingaRight;
        public bool SetFinished;
        public TeamSide SetWinner;
        public TeamSide ServingTeam;

        // AI Partner quick pings (TTL in seconds)
        public float PingSobeTimerS;
        public float PingSoltaTimerS;

        public void CopyFrom(WorldState source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            Tick = source.Tick;
            HitstopTimerS = source.HitstopTimerS;
            Ball = source.Ball;
            ScoreLeft = source.ScoreLeft;
            ScoreRight = source.ScoreRight;
            GingaLeft = source.GingaLeft;
            GingaRight = source.GingaRight;
            SetFinished = source.SetFinished;
            SetWinner = source.SetWinner;
            ServingTeam = source.ServingTeam;
            PingSobeTimerS = source.PingSobeTimerS;
            PingSoltaTimerS = source.PingSoltaTimerS;

            if (Players == null || Players.Length != source.Players.Length)
                Players = new PlayerState[source.Players.Length];
            if (Craters == null || Craters.Length != source.Craters.Length)
                Craters = new CraterState[source.Craters.Length];

            Array.Copy(source.Players, Players, source.Players.Length);
            Array.Copy(source.Craters, Craters, source.Craters.Length);
        }

        public WorldState Clone()
        {
            var copy = new WorldState();
            copy.CopyFrom(this);
            return copy;
        }
    }
}

using System;

namespace Ginga.Core
{
    [Serializable]
    public sealed class CoreConfig
    {
        public int FixedStepHz = 120;
        public float DeltaTime => 1.0f / FixedStepHz;

        // Court (16m x 9m, vertical net at X = 0)
        public float CourtHalfLengthX = 8.0f;
        public float CourtHalfWidthY = 4.5f;
        public float NetHeightZ = 2.20f;
        public float NetTapeThickness = 0.08f;

        // Ball physics
        public float BallRadius = 0.11f;
        public float Gravity = 9.81f;
        public float AirDragCoeff = 0.045f;
        public float MagnusCoeff = 0.18f;
        public float NetTapeRestitution = 0.42f;
        public float SandBounceRestitution = 0.58f;
        public float MaxBallSpeedNormal = 24.0f;
        public float MaxBallSpeedSuper = 28.0f;

        // Timing windows (ms)
        public float PerfectWindowMs = 65f;
        public float GoodWindowMs = 165f;
        public float PoorWindowMs = 280f;

        // Barra de Ginga
        public int GingaMax = 100;
        public int GingaPerfectGain = 14;
        public int GingaGoodGain = 7;
        public int GingaPoorGain = 2;
        public int GingaCombo3PerfectBonus = 18;
        public int GingaSuperDefenseBonus = 25;

        // Rules (Arcade Híbrido)
        public int PointsToWinSet = 7;
        public bool WinByTwo = true;
        public int PointCap = 9;
        public int MaxTouchesPerSide = 3;
        public int SamePlayerTouchLockMs = 350;

        // Movement & Peixinho
        public float MoveMaxSpeed = 5.80f;
        public float SandAccel = 28.0f;
        public float SandDecel = 32.0f;
        public float TouchReach = 1.35f;
        public float PeixinhoReach = 2.45f;
        public float PeixinhoSpeed = 10.5f;
        public float PeixinhoDurationS = 0.260f;
        public float PeixinhoRecoveryS = 0.320f;
        public float PeixinhoCooldownS = 1.40f;
        public float InputBufferS = 0.120f;
        public float CoyoteTimeS = 0.090f;
        public float SpecialCooldownS = 6.0f;

        // Safety Caps (Etapa 2)
        public float MoveSpeedMultMin = 0.55f;
        public float MoveSpeedMultMax = 1.45f;
        public float PerfectWindowMultMin = 0.75f;
        public float PerfectWindowMultMax = 1.65f;
        public float PeixinhoMinCooldownS = 0.45f;
        public int MaxExtraSandBouncePerSet = 1;

        // Shark Attack Meteoro
        public float SharkAttackSpeedMult = 1.45f;
        public float SharkAttackHitstopS = 0.180f;
        public float SharkAttackCraterRadius = 1.60f;
        public float SharkAttackCraterDurationS = 6.0f;
        public float SharkAttackCraterSlowMult = 0.60f;
    }

    [Serializable]
    public struct PhysicsModifiers
    {
        public float GravityMult;
        public float DragMult;
        public float MagnusMult;
        public float PerfectWindowMult;
        public float MoveSpeedMult;
        public Vec2 WindXY;
        public int ExtraSandBounceCount;

        public static PhysicsModifiers Default => new PhysicsModifiers
        {
            GravityMult = 1.0f,
            DragMult = 1.0f,
            MagnusMult = 1.0f,
            PerfectWindowMult = 1.0f,
            MoveSpeedMult = 1.0f,
            WindXY = Vec2.Zero,
            ExtraSandBounceCount = 0
        };
    }
}

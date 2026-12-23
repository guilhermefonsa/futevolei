using System;

namespace Ginga.Core
{
    public struct BallStepResult
    {
        public bool HitGround;
        public bool UsedExtraSandBounce;
        public bool HitNetTape;
        public bool HitNetBody;
        public bool CrossedNet;
        public TeamSide GroundSide;
    }

    /// <summary>
    /// Deterministic 120 Hz RK4 ball integrator with swept net/tape CCD and sand bounce.
    /// </summary>
    public static class BallPhysics
    {
        public static Vec3 ComputeAcceleration(Vec3 vel, Vec3 spin, CoreConfig cfg, PhysicsModifiers mods)
        {
            float g = cfg.Gravity * mods.GravityMult;
            float drag = cfg.AirDragCoeff * mods.DragMult;
            float magnus = cfg.MagnusCoeff * mods.MagnusMult;

            float speed = vel.Magnitude;
            Vec3 dragAcc = speed > 1e-5f ? vel * (-drag * speed) : Vec3.Zero;
            Vec3 magnusAcc = Vec3.Cross(spin, vel) * magnus;

            return new Vec3(
                dragAcc.X + magnusAcc.X + mods.WindXY.X,
                dragAcc.Y + magnusAcc.Y + mods.WindXY.Y,
                -g + dragAcc.Z + magnusAcc.Z
            );
        }

        public static BallStepResult StepRK4(ref BallState ball, CoreConfig cfg, PhysicsModifiers mods)
        {
            var result = new BallStepResult();
            if (ball.Phase == BallPhase.ServeReady || ball.Phase == BallPhase.Dead)
                return result;

            float dt = cfg.DeltaTime;
            Vec3 p0 = ball.Position;
            Vec3 v0 = ball.Velocity;

            // RK4 integration
            Vec3 a1 = ComputeAcceleration(v0, ball.Spin, cfg, mods);
            Vec3 v2 = v0 + a1 * (0.5f * dt);
            Vec3 a2 = ComputeAcceleration(v2, ball.Spin, cfg, mods);
            Vec3 v3 = v0 + a2 * (0.5f * dt);
            Vec3 a3 = ComputeAcceleration(v3, ball.Spin, cfg, mods);
            Vec3 v4 = v0 + a3 * dt;
            Vec3 a4 = ComputeAcceleration(v4, ball.Spin, cfg, mods);

            Vec3 p1 = p0 + (v0 + 2f * v2 + 2f * v3 + v4) * (dt / 6f);
            Vec3 v1 = v0 + (a1 + 2f * a2 + 2f * a3 + a4) * (dt / 6f);

            // Clamp velocity to safety cap (Etapa 2)
            float maxSpeed = ball.IsSuperSharkAttack ? cfg.MaxBallSpeedSuper : cfg.MaxBallSpeedNormal;
            float curSpeed = v1.Magnitude;
            if (curSpeed > maxSpeed)
                v1 = v1 * (maxSpeed / curSpeed);

            // Swept CCD for vertical net plane (X = 0)
            if ((p0.X < 0f && p1.X >= 0f) || (p0.X > 0f && p1.X <= 0f))
            {
                float tCross = Math.Abs(p0.X) / (Math.Abs(p0.X) + Math.Abs(p1.X) + 1e-6f);
                float zCross = p0.Z + (p1.Z - p0.Z) * tCross;
                float tapeBottom = cfg.NetHeightZ - cfg.NetTapeThickness;
                float tapeTop = cfg.NetHeightZ + cfg.BallRadius;

                if (zCross < tapeBottom)
                {
                    // Hit lower net body -> rebounds back onto originating side
                    result.HitNetBody = true;
                    p1.X = p0.X < 0f ? -cfg.BallRadius : cfg.BallRadius;
                    v1.X = -v1.X * 0.25f;
                    v1.Z *= 0.5f;
                }
                else if (zCross <= tapeTop)
                {
                    // Hit net tape -> Arcade Híbrido: ball stays live with deflected bounce!
                    result.HitNetTape = true;
                    result.CrossedNet = true;
                    v1.X *= cfg.NetTapeRestitution + 0.35f;
                    v1.Z = Math.Max(2.2f, Math.Abs(v1.Z) * cfg.NetTapeRestitution);
                    ball.TouchesOnCurrentSide = 0;
                    ball.PerfectTouchesInChain = 0;
                    ball.RallyCrossings++;
                }
                else
                {
                    // Clean net crossing
                    result.CrossedNet = true;
                    ball.TouchesOnCurrentSide = 0;
                    ball.PerfectTouchesInChain = 0;
                    ball.RallyCrossings++;
                }
            }

            // Ground collision (Z <= BallRadius)
            if (p1.Z <= cfg.BallRadius)
            {
                p1.Z = cfg.BallRadius;
                result.GroundSide = p1.X < 0f ? TeamSide.Left : TeamSide.Right;

                // Check Protetor Solar FPS 1000 extra sand bounce
                if (result.GroundSide == TeamSide.Left && ball.RemainingExtraBouncesLeft > 0)
                {
                    ball.RemainingExtraBouncesLeft--;
                    v1.Z = Math.Max(5.8f, Math.Abs(v1.Z) * cfg.SandBounceRestitution);
                    v1.X *= 0.65f;
                    v1.Y *= 0.65f;
                    result.UsedExtraSandBounce = true;
                }
                else if (result.GroundSide == TeamSide.Right && ball.RemainingExtraBouncesRight > 0)
                {
                    ball.RemainingExtraBouncesRight--;
                    v1.Z = Math.Max(5.8f, Math.Abs(v1.Z) * cfg.SandBounceRestitution);
                    v1.X *= 0.65f;
                    v1.Y *= 0.65f;
                    result.UsedExtraSandBounce = true;
                }
                else
                {
                    result.HitGround = true;
                    ball.Phase = BallPhase.Dead;
                    v1 = Vec3.Zero;
                }
            }

            ball.Position = p1;
            ball.Velocity = v1;
            return result;
        }

        /// <summary>
        /// Simulates a value copy of the ball forward using the exact RK4 integrator
        /// to predict landing position and time-to-sweet-spot for the Timing Ring UI.
        /// </summary>
        public static BallLandingPrediction PredictLanding(
            BallState ball,
            CoreConfig cfg,
            PhysicsModifiers mods,
            int maxTicks = 360)
        {
            var pred = new BallLandingPrediction
            {
                LandingXY = ball.Position.XY,
                SweetSpotXY = ball.Position.XY,
                TimeToSweetSpotS = 0f,
                TimeToGroundS = 0f,
                Valid = false
            };

            if (ball.Phase == BallPhase.Dead || ball.Phase == BallPhase.ServeReady)
                return pred;

            BallState sim = ball;
            sim.RemainingExtraBouncesLeft = 0;
            sim.RemainingExtraBouncesRight = 0;
            bool foundSweetSpot = false;

            for (int t = 1; t <= maxTicks; t++)
            {
                float prevZ = sim.Position.Z;
                var step = StepRK4(ref sim, cfg, mods);

                if (!foundSweetSpot && sim.Velocity.Z <= 0f && prevZ >= 1.15f && sim.Position.Z <= 1.15f)
                {
                    foundSweetSpot = true;
                    pred.SweetSpotXY = sim.Position.XY;
                    pred.TimeToSweetSpotS = t * cfg.DeltaTime;
                }

                if (step.HitGround)
                {
                    pred.LandingXY = sim.Position.XY;
                    pred.TimeToGroundS = t * cfg.DeltaTime;
                    if (!foundSweetSpot)
                    {
                        pred.SweetSpotXY = pred.LandingXY;
                        pred.TimeToSweetSpotS = pred.TimeToGroundS;
                    }
                    pred.Valid = true;
                    return pred;
                }
            }

            pred.LandingXY = sim.Position.XY;
            pred.TimeToGroundS = maxTicks * cfg.DeltaTime;
            if (!foundSweetSpot)
            {
                pred.SweetSpotXY = pred.LandingXY;
                pred.TimeToSweetSpotS = pred.TimeToGroundS;
            }
            pred.Valid = true;
            return pred;
        }
    }

    public struct BallLandingPrediction
    {
        public Vec2 LandingXY;
        public Vec2 SweetSpotXY;
        public float TimeToSweetSpotS;
        public float TimeToGroundS;
        public bool Valid;
    }
}


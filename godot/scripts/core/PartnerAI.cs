using System;

namespace Ginga.Core
{
    /// <summary>
    /// AI Partner decision logic (Etapa 4): player-priority ball arbitration,
    /// quick pings ("Sobe!" / "Solta!"), and zero autonomous Barra de Ginga spending.
    /// </summary>
    public static class PartnerAI
    {
        public const float PlayerIntentDotThreshold = 0.55f;

        public static InputFrame ComputePartnerInput(
            WorldState state,
            int aiIndex,
            int humanIndex,
            CoreConfig cfg)
        {
            var input = new InputFrame();
            var ai = state.Players[aiIndex];
            var human = state.Players[humanIndex];
            var ball = state.Ball;

            if (ball.Phase == BallPhase.Dead || ball.Phase == BallPhase.ServeReady)
                return input;

            bool ballOnLeft = ball.Position.X < 0f || ball.Velocity.X < 0f;
            if (!ballOnLeft)
            {
                // Cover complementary space while ball is on enemy side
                Vec2 home = new Vec2(-4.0f, human.Position.Y >= 0f ? -2.0f : 2.0f);
                input.Move = SteerTowards(ai.Position, home);
                return input;
            }

            Vec2 targetXY = ball.Position.XY;
            bool shouldAIIntercept = ShouldAIIntercept(state, ai, human, targetXY, cfg);

            if (shouldAIIntercept)
            {
                input.Move = SteerTowards(ai.Position, targetXY);
                float dist = Vec2.Distance(ai.Position, targetXY);

                if (dist <= cfg.TouchReach && ball.Position.Z <= 2.3f)
                {
                    // Never spend Barra de Ginga autonomously — only when "Solta!" ping is active
                    if (state.PingSoltaTimerS > 0f)
                    {
                        if (state.GingaLeft >= cfg.GingaMax)
                            input.SuperPressed = true;
                        else
                            input.AttackPressed = true;
                    }
                    else if (state.PingSobeTimerS > 0f || ball.TouchesOnCurrentSide < 2)
                    {
                        input.TouchPressed = true;
                    }
                    else
                    {
                        input.AttackPressed = true;
                    }
                }
                else if (dist <= cfg.PeixinhoReach && ball.Position.Z <= 0.65f && ball.Velocity.Z < 0f)
                {
                    input.DivePressed = true;
                }
            }
            else
            {
                // Human has priority: move into complementary quadrant ready for 2nd/3rd touch
                Vec2 support = new Vec2(
                    human.Position.X < -4.0f ? -2.6f : -4.8f,
                    human.Position.Y >= 0f ? -1.8f : 1.8f
                );
                input.Move = SteerTowards(ai.Position, support);
            }

            return input;
        }

        public static bool ShouldAIIntercept(
            WorldState state,
            PlayerState ai,
            PlayerState human,
            Vec2 ballXY,
            CoreConfig cfg)
        {
            // Respect consecutive-touch lock: if human just touched, AI prepares 2nd touch
            if (state.Ball.LastTouchPlayerId == human.PlayerId && state.Ball.TouchesOnCurrentSide == 1)
                return true;

            if (state.Ball.LastTouchPlayerId == ai.PlayerId)
                return false;

            Vec2 toBall = (ballXY - human.Position).Normalized;
            Vec2 humanDir = human.Velocity.Normalized;
            float intentDot = human.Velocity.Magnitude > 0.3f ? Vec2.Dot(humanDir, toBall) : 0f;

            float distHuman = Vec2.Distance(human.Position, ballXY);
            float distAI = Vec2.Distance(ai.Position, ballXY);

            // Human moving intentionally toward the ball within reasonable reach gets priority
            if (intentDot > PlayerIntentDotThreshold && distHuman <= distAI + 1.5f)
                return false;

            return distAI < distHuman;
        }

        public static InputFrame ComputeEnemyInput(
            WorldState state,
            int aiIndex,
            int partnerIndex,
            CoreConfig cfg)
        {
            var input = new InputFrame();
            var ai = state.Players[aiIndex];
            var partner = state.Players[partnerIndex];
            var ball = state.Ball;

            if (ball.Phase == BallPhase.Dead || ball.Phase == BallPhase.ServeReady)
                return input;

            bool ballComingRight = ball.Position.X > 0f || ball.Velocity.X > 0f;
            if (!ballComingRight)
            {
                float laneY = aiIndex % 2 == 0 ? -1.8f : 1.8f;
                Vec2 home = new Vec2(4.2f, laneY);
                input.Move = SteerTowards(ai.Position, home);
                return input;
            }

            Vec2 targetXY = ball.Position.XY;
            float distSelf = Vec2.Distance(ai.Position, targetXY);
            float distPartner = Vec2.Distance(partner.Position, targetXY);

            bool iShouldGo = (ball.LastTouchPlayerId != ai.PlayerId)
                && (ball.LastTouchPlayerId == partner.PlayerId || distSelf <= distPartner + 0.15f);

            if (iShouldGo)
            {
                input.Move = SteerTowards(ai.Position, targetXY);
                if (distSelf <= cfg.TouchReach && ball.Position.Z <= 2.3f && ball.Position.X >= -0.1f)
                {
                    if (ball.TouchesOnCurrentSide >= 2)
                        input.AttackPressed = true;
                    else
                        input.TouchPressed = true;
                }
                else if (distSelf <= cfg.PeixinhoReach && ball.Position.Z <= 0.65f && ball.Velocity.Z < 0f && ball.Position.X > 0.2f)
                {
                    input.DivePressed = true;
                }
            }
            else
            {
                Vec2 support = new Vec2(
                    partner.Position.X > 4.0f ? 2.6f : 4.8f,
                    partner.Position.Y >= 0f ? -1.8f : 1.8f
                );
                input.Move = SteerTowards(ai.Position, support);
            }

            return input;
        }

        private static Vec2 SteerTowards(Vec2 from, Vec2 to)
        {
            Vec2 diff = to - from;
            return diff.Magnitude > 0.15f ? diff.Normalized : Vec2.Zero;
        }
    }
}


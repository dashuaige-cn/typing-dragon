using System;
using System.Collections.Generic;

namespace TypingDragon
{
    internal enum PetExpression
    {
        Idle,
        Laugh,
        FastLaugh
    }

    internal sealed class Particle
    {
        public float X, Y, Alpha, Angle;
        public int Style;
        internal float VelocityX, VelocityY;
    }

    internal sealed class Pose
    {
        private const int FastThreshold = 11;
        private const double TypingHold = 1.22;
        private const double FastHold = 1.3;

        public float MousePress;
        public int LastKey = -1;
        public PetExpression Expression { get; private set; }
        public double TypingSeconds { get; private set; }
        public IReadOnlyList<Particle> Particles { get { return particles; } }

        private readonly List<Particle> particles = new List<Particle>();
        private readonly Queue<double> recentPresses = new Queue<double>();
        private readonly Random random = new Random();
        private double time, firstTyped, lastTyped = -2, fastUntil;

        public void Key(bool right, double now)
        {
            if (now - lastTyped >= TypingHold && now >= fastUntil)
                firstTyped = now;
            lastTyped = now;
            LastKey = random.Next(0, 3) * 10 + random.Next(right ? 5 : 0, right ? 10 : 5);
            TrimPresses(now);
            if (recentPresses.Count == FastThreshold)
                recentPresses.Dequeue();
            recentPresses.Enqueue(now);
            if (recentPresses.Count == FastThreshold)
                fastUntil = now + FastHold;
            UpdateExpression(now);

            if (particles.Count == 14)
                particles.RemoveAt(0);
            particles.Add(new Particle
            {
                X = right ? 205 : 137,
                Y = 177,
                Alpha = 1,
                Angle = random.Next(-18, 19),
                Style = random.Next(4),
                VelocityX = random.Next(-34, 35),
                VelocityY = random.Next(-145, -104)
            });
        }

        public void Click()
        {
            MousePress = 1;
        }

        public void Advance(double now)
        {
            float dt = (float)Math.Min(now - time, 0.08);
            time = now;
            TrimPresses(now);
            UpdateExpression(now);

            MousePress = Math.Max(0, MousePress - 5.8f * dt);
            if (now - lastTyped > 0.16)
                LastKey = -1;

            for (int i = particles.Count - 1; i >= 0; i--)
            {
                Particle particle = particles[i];
                particle.Alpha -= dt * 1.7f;
                if (particle.Alpha <= 0)
                {
                    particles.RemoveAt(i);
                    continue;
                }
                particle.X += particle.VelocityX * dt;
                particle.Y += particle.VelocityY * dt;
                particle.VelocityY += 205 * dt;
                particle.Angle += particle.VelocityX * dt;
            }
        }

        private void UpdateExpression(double now)
        {
            if (now < fastUntil)
                Expression = PetExpression.FastLaugh;
            else if (now - lastTyped < TypingHold)
                Expression = PetExpression.Laugh;
            else
                Expression = PetExpression.Idle;

            TypingSeconds = Expression == PetExpression.Idle ? 0 : now - firstTyped;
        }

        private void TrimPresses(double now)
        {
            while (recentPresses.Count != 0 && now - recentPresses.Peek() > 1)
                recentPresses.Dequeue();
        }
    }
}

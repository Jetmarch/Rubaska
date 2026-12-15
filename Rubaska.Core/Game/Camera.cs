using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Rubaska.Core
{
    /// <summary>
    /// Represents a camera in 2D space
    /// Follows a specified target by lerping position every frame
    /// Must be updated AFTER all game logic
    /// </summary>
    class Camera2D
    {
        private const float ShakeDecay = 30f;
        private static readonly Random random = new Random();

        private float _shake;
        private float _followSpeed = 5f;
        private Vector2 _position;

        public Viewport Viewport { get; set; }
        public Rectangle WorldBounds { get; set; }
        public bool ClampToWorld { get; set; } = true;

        /// <summary>
        /// The world-space position of the top-left corner of the view.
        /// </summary>
        public Vector2 Position
        {
            get => _position;
            set
            {
                _position = value;
                ClampPosition();
            }
        }

        /// <summary>
        /// The world-space point the camera centers on while following.
        /// </summary>
        public Vector2 Target { get; set; }

        /// <summary>
        /// The world-space velocity of the target, used to shift the view ahead of movement.
        /// </summary>
        public Vector2 TargetVelocity { get; set; }

        /// <summary>
        /// How many seconds of target velocity are projected ahead of the target. 0 disables lookahead.
        /// </summary>
        public float LookaheadTime { get; set; }

        public float FollowSpeed
        {
            get => _followSpeed;
            set => _followSpeed = value;
        }

        /// <summary>
        /// The transformation matrix to pass to SpriteBatch.Begin.
        /// </summary>
        public Matrix Transform { get; private set; } = Matrix.Identity;

        /// <summary>
        /// Constructs a camera object with specified player-target
        /// </summary>
        public Camera2D(Viewport viewport, Rectangle worldBounds)
        {
            Viewport = viewport;
            WorldBounds = worldBounds;
        }

        /// <summary>
        /// Adds a shake impulse to the camera, decaying over time.
        /// </summary>
        public void Shake(float intensity)
        {
            _shake = Math.Max(_shake, intensity);
        }

        public void ResetShake()
        {
            _shake = 0f;
        }

        public void Update(GameTime gameTime)
        {
            float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;

            Vector2 desired = Target + TargetVelocity * LookaheadTime - new Vector2(Viewport.Width, Viewport.Height) / 2f;
            float t = MathHelper.Clamp(_followSpeed * deltaTime, 0f, 1f);
            _position = Vector2.Lerp(_position, desired, t);
            ClampPosition();

            Vector2 shakeOffset = Vector2.Zero;
            if (_shake > 0f)
            {
                shakeOffset = new Vector2(
                    (float)random.NextDouble() * 2f - 1f,
                    (float)random.NextDouble() * 2f - 1f) * _shake;
                _shake = Math.Max(0f, _shake - ShakeDecay * deltaTime);
            }

            Vector2 offset = _position + shakeOffset;
            Transform = Matrix.CreateTranslation(-offset.X, -offset.Y, 0f);
        }

        private void ClampPosition()
        {
            if (!ClampToWorld)
                return;

            float maxX = Math.Max(WorldBounds.Left, WorldBounds.Right - Viewport.Width);
            float maxY = Math.Max(WorldBounds.Top, WorldBounds.Bottom - Viewport.Height);

            _position.X = MathHelper.Clamp(_position.X, WorldBounds.Left, maxX);
            _position.Y = MathHelper.Clamp(_position.Y, WorldBounds.Top, maxY);
        }
    }
}

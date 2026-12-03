using System;
using Microsoft.Xna.Framework;

namespace Rubaska.Core
{
	/// <summary>
	/// Represents a camera in 2D space
	/// Follows a specified target by lerping position every frame
	/// Must be updated AFTER all game logic
	/// </summary>
	class Camera
	{

		private Vector2 _position;
		private Matrix _viewMatrix;
		private float _shake;
		private Target _target;
		private float _followSpeed;
		

		/// <summary>
		/// Constructs a camera object with specified player-target
		/// </summary>
		public Camera(Target target)
		{
			_target = target;
			_position = target.Position;
		}

		public void Draw(GameTime gameTime, SpriteBatch spriteBatch)
		{
			//Magik!
		}

		public void Update(GameTime gameTime)
		{
			//Interpolate camera's position to target position
		}
	}

	/// <summary>
	/// Contract for an objects that can be positioned on a scene
	/// </summary>
	interface IPositionable
	{
		Vector2 Position { get; set;}
	}

	/// <summary>
	/// Wrapper for the targetable object
	/// </summary>
	class Target
	{
		public IPositionable Position { get; set; }
	}
}

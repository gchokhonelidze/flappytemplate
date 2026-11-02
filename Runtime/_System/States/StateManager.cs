#nullable enable

using UnityEngine;

namespace FlappyTemplate
{
	// Woken ahead of every other script. Unity wakes the objects of a scene in an order it does not promise,
	// and a component that looked for Inst in its own Awake or OnEnable - the navbar, or a game's freespin
	// counter - found it null whenever it happened to be woken first, never subscribed, and missed the
	// events it was there for: a Home button that only appeared once something else repainted the bar, a
	// freespin count the player was never shown.
	[DefaultExecutionOrder(-10000)]
	public class StateManager : MonoBehaviour
	{
		public static StateManager Inst { get; private set; } = null!;

		[SerializeField]
		public MainState MainState = new();

		[SerializeField]
		public MultiState MultiState = new();

		// [SerializeField]
		// public MainEvents _Events = new();

		[HideInInspector]
		public MainEvents Events = new();

		void Awake()
		{
			Inst = this;
		}
	}
}

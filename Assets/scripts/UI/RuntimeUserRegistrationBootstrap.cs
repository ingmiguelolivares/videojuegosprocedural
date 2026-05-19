using UnityEngine;
using VideojuegosProcedural.API;

namespace VideojuegosProcedural.UI
{
	public static class RuntimeUserRegistrationBootstrap
	{
		// Auto-create the registration canvas at runtime so it's always available.
		// Disable by defining VP_DISABLE_REGISTRATION_UI in Player Settings > Scripting Define Symbols.
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
		private static void Create()
		{
#if VP_DISABLE_REGISTRATION_UI
			return;
#else
			if (Object.FindAnyObjectByType<RuntimeUserRegistrationCanvas>() != null)
			{
				return;
			}

			var go = new GameObject("RuntimeUserRegistrationUI");
			var ui = go.AddComponent<RuntimeUserRegistrationCanvas>();

			// Try auto-load settings asset if present in Resources.
			var settings = Resources.Load<UsersApiSettings>("UsersApiSettings");
			if (settings != null)
			{
				ui.settings = settings;
			}
#endif
		}
	}
}


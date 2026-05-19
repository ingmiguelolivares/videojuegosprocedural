using UnityEngine;

namespace VideojuegosProcedural.API
{
	// Keep API base URL configurable per project/environment.
	[CreateAssetMenu(menuName = "VideojuegosProcedural/API/Users API Settings", fileName = "UsersApiSettings")]
	public sealed class UsersApiSettings : ScriptableObject
	{
		[Tooltip("Base URL sin slash final. Ej: https://tj106s5vb6.execute-api.us-east-1.amazonaws.com")]
		public string baseUrl = "https://tj106s5vb6.execute-api.us-east-1.amazonaws.com";

		[Tooltip("Nombre fijo por aplicación, usado en PUT /resultados (appName).")]
		public string appName = "experimento-vr";
	}
}


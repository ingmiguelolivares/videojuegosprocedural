using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace VideojuegosProcedural.API
{
	public sealed class UsersApiClient
	{
		public string BaseUrl { get; }

		public UsersApiClient(string baseUrl)
		{
			BaseUrl = (baseUrl ?? "").TrimEnd('/');
		}

		public IEnumerator PostUsuario(CreateUserRequest request, Action<ApiResult> onDone)
		{
			if (request == null)
			{
				onDone?.Invoke(ApiResult.Fail(0, null, "request is null"));
				yield break;
			}

			if (string.IsNullOrWhiteSpace(request.userId) ||
			    string.IsNullOrWhiteSpace(request.firstName) ||
			    string.IsNullOrWhiteSpace(request.lastName))
			{
				onDone?.Invoke(ApiResult.Fail(0, null, "Campos requeridos: userId, firstName, lastName"));
				yield break;
			}

			var url = $"{BaseUrl}/usuarios";

			var bodyObj = new System.Collections.Generic.Dictionary<string, object>
			{
				["userId"] = request.userId.Trim(),
				["firstName"] = request.firstName.Trim(),
				["lastName"] = request.lastName.Trim(),
				["enabled"] = request.enabled
			};

			var json = MiniJson.Serialize(bodyObj);
			using var uwr = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
			uwr.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
			uwr.downloadHandler = new DownloadHandlerBuffer();
			uwr.SetRequestHeader("Content-Type", "application/json");

			yield return uwr.SendWebRequest();
			onDone?.Invoke(ToResult(uwr));
		}

		public IEnumerator GetUsuarios(bool all, bool full, Action<ApiResult> onDone)
		{
			var url = $"{BaseUrl}/usuarios";
			if (all)
			{
				url += "?all=true";
			}
			else if (full)
			{
				url += "?full=true";
			}

			using var uwr = UnityWebRequest.Get(url);
			yield return uwr.SendWebRequest();
			onDone?.Invoke(ToResult(uwr));
		}

		public IEnumerator PutResultados(PutResultadosRequest request, Action<ApiResult> onDone)
		{
			if (request == null)
			{
				onDone?.Invoke(ApiResult.Fail(0, null, "request is null"));
				yield break;
			}

			if (string.IsNullOrWhiteSpace(request.appName) ||
			    string.IsNullOrWhiteSpace(request.userId) ||
			    request.sessionNumber <= 0)
			{
				onDone?.Invoke(ApiResult.Fail(0, null, "Campos requeridos: appName, userId, sessionNumber (>0)"));
				yield break;
			}

			var url = $"{BaseUrl}/resultados";
			var json = MiniJson.Serialize(request.ToDictionary());

			using var uwr = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPUT);
			uwr.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
			uwr.downloadHandler = new DownloadHandlerBuffer();
			uwr.SetRequestHeader("Content-Type", "application/json");

			yield return uwr.SendWebRequest();
			onDone?.Invoke(ToResult(uwr));
		}

		private static ApiResult ToResult(UnityWebRequest uwr)
		{
			var status = uwr.responseCode;
			var body = uwr.downloadHandler != null ? uwr.downloadHandler.text : null;

			if (uwr.result == UnityWebRequest.Result.Success && status >= 200 && status < 300)
			{
				return ApiResult.Success(status, body);
			}

			var error = !string.IsNullOrWhiteSpace(uwr.error) ? uwr.error : $"HTTP {status}";
			return ApiResult.Fail(status, body, error);
		}
	}
}


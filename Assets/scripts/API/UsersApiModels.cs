using System;
using System.Collections.Generic;

namespace VideojuegosProcedural.API
{
	[Serializable]
	public sealed class CreateUserRequest
	{
		public string userId;
		public string firstName;
		public string lastName;
		public bool enabled = true;
	}

	[Serializable]
	public sealed class PutResultadosRequest
	{
		public string appName;
		public string userId;
		public int sessionNumber;
		public string experimentDate; // yyyy-MM-dd (optional)
		public double? score; // optional
		public object payload; // Dictionary<string, object> or List<object> or primitive

		public Dictionary<string, object> ToDictionary()
		{
			var dict = new Dictionary<string, object>
			{
				["appName"] = appName,
				["userId"] = userId,
				["sessionNumber"] = sessionNumber
			};

			if (!string.IsNullOrWhiteSpace(experimentDate))
			{
				dict["experimentDate"] = experimentDate;
			}

			if (score.HasValue)
			{
				dict["score"] = score.Value;
			}

			if (payload != null)
			{
				dict["payload"] = payload;
			}

			return dict;
		}
	}

	public sealed class ApiResult
	{
		public bool Ok { get; }
		public long StatusCode { get; }
		public string RawBody { get; }
		public string Error { get; }

		private ApiResult(bool ok, long statusCode, string rawBody, string error)
		{
			Ok = ok;
			StatusCode = statusCode;
			RawBody = rawBody;
			Error = error;
		}

		public static ApiResult Success(long statusCode, string rawBody) => new ApiResult(true, statusCode, rawBody, null);
		public static ApiResult Fail(long statusCode, string rawBody, string error) => new ApiResult(false, statusCode, rawBody, error);
	}
}


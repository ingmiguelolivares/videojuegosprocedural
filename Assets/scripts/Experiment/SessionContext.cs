using System;
using System.Collections.Generic;

namespace VideojuegosProcedural.Experiment
{
	public static class SessionContext
	{
		public sealed class StateSnapshot
		{
			public string UserId { get; internal set; }
			public int SessionNumber { get; internal set; }
			public string ExperimentDate { get; internal set; } // yyyy-MM-dd
			public double? Score { get; internal set; }
			public Dictionary<string, object> Payload { get; internal set; } = new Dictionary<string, object>();
			public string LastApiStatus { get; internal set; }
		}

		private static readonly object Sync = new object();
		private static readonly StateSnapshot State = new StateSnapshot();

		public static event Action<StateSnapshot> OnChanged;

		public static StateSnapshot GetSnapshot()
		{
			lock (Sync)
			{
				return Clone(State);
			}
		}

		public static void SetUser(string userId)
		{
			lock (Sync)
			{
				State.UserId = userId;
			}
			RaiseChanged();
		}

		public static void SetSessionNumber(int sessionNumber)
		{
			lock (Sync)
			{
				State.SessionNumber = sessionNumber;
			}
			RaiseChanged();
		}

		public static void SetExperimentDate(string yyyyMmDd)
		{
			lock (Sync)
			{
				State.ExperimentDate = yyyyMmDd;
			}
			RaiseChanged();
		}

		public static void SetScore(double? score)
		{
			lock (Sync)
			{
				State.Score = score;
			}
			RaiseChanged();
		}

		public static void UpsertPayloadValue(string key, object value)
		{
			if (string.IsNullOrWhiteSpace(key))
			{
				return;
			}

			lock (Sync)
			{
				State.Payload[key] = value;
			}
			RaiseChanged();
		}

		public static void ReplacePayload(Dictionary<string, object> payload)
		{
			lock (Sync)
			{
				State.Payload = payload ?? new Dictionary<string, object>();
			}
			RaiseChanged();
		}

		public static void SetLastApiStatus(string status)
		{
			lock (Sync)
			{
				State.LastApiStatus = status;
			}
			RaiseChanged();
		}

		private static void RaiseChanged()
		{
			var snapshot = GetSnapshot();
			OnChanged?.Invoke(snapshot);
		}

		private static StateSnapshot Clone(StateSnapshot source)
		{
			return new StateSnapshot
			{
				UserId = source.UserId,
				SessionNumber = source.SessionNumber,
				ExperimentDate = source.ExperimentDate,
				Score = source.Score,
				LastApiStatus = source.LastApiStatus,
				Payload = source.Payload != null ? new Dictionary<string, object>(source.Payload) : new Dictionary<string, object>()
			};
		}
	}
}


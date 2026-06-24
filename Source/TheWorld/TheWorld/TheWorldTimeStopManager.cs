using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace TheWorld
{
    public sealed class TheWorldTimeStopSession
    {
        public readonly Pawn Caster;
        public readonly Map Map;
        public readonly float DurationSeconds;
        private float elapsedSeconds;
        private float lastRealtime;

        public TheWorldTimeStopSession(Pawn caster, float durationSeconds)
        {
            Caster = caster;
            Map = caster.Map;
            lastRealtime = Time.realtimeSinceStartup;
            DurationSeconds = Mathf.Max(0.1f, durationSeconds);
        }

        public float AgeSeconds => Mathf.Max(0f, elapsedSeconds);
        public float Progress => Mathf.Clamp01(AgeSeconds / DurationSeconds);
        public bool Expired => AgeSeconds >= DurationSeconds;

        public void UpdateClock()
        {
            float now = Time.realtimeSinceStartup;
            float delta = Mathf.Max(0f, now - lastRealtime);
            lastRealtime = now;

            if (!IsGamePaused)
            {
                elapsedSeconds += delta;
            }
        }

        private static bool IsGamePaused
        {
            get
            {
                TickManager tickManager = Find.TickManager;
                return tickManager != null && tickManager.Paused;
            }
        }

        public bool IsValid
        {
            get
            {
                return Caster != null
                    && Map != null
                    && Caster.Spawned
                    && !Caster.Destroyed
                    && !Caster.Dead
                    && Caster.Map == Map;
            }
        }
    }

    public static class TheWorldTimeStopManager
    {
        private static readonly Dictionary<int, TheWorldTimeStopSession> SessionsByMapId =
            new Dictionary<int, TheWorldTimeStopSession>();

        private static readonly List<int> TmpExpiredMapIds = new List<int>();

        public static void Start(Pawn caster, float durationSeconds)
        {
            if (caster?.Map == null || caster.Dead)
            {
                return;
            }

            var session = new TheWorldTimeStopSession(caster, durationSeconds);
            SessionsByMapId[caster.Map.uniqueID] = session;

            MapComponent_TheWorldOverlay overlay = caster.Map.GetComponent<MapComponent_TheWorldOverlay>();
            overlay?.NotifySessionStarted(session);
        }

        public static bool TryGetSession(Map map, out TheWorldTimeStopSession session)
        {
            session = null;
            if (map == null || !SessionsByMapId.TryGetValue(map.uniqueID, out session))
            {
                return false;
            }

            session?.UpdateClock();
            if (session == null || !session.IsValid || session.Expired)
            {
                SessionsByMapId.Remove(map.uniqueID);
                session = null;
                return false;
            }

            return true;
        }

        public static bool ShouldAllowTick(Thing thing)
        {
            if (thing == null)
            {
                return true;
            }

            Map map = thing.Map;
            if (map == null || !TryGetSession(map, out TheWorldTimeStopSession session))
            {
                return true;
            }

            return ReferenceEquals(thing, session.Caster);
        }

        public static void CleanupExpired()
        {
            if (SessionsByMapId.Count == 0)
            {
                return;
            }

            TmpExpiredMapIds.Clear();
            foreach (KeyValuePair<int, TheWorldTimeStopSession> pair in SessionsByMapId)
            {
                TheWorldTimeStopSession session = pair.Value;
                session?.UpdateClock();
                if (session == null || !session.IsValid || session.Expired)
                {
                    TmpExpiredMapIds.Add(pair.Key);
                }
            }

            for (int i = 0; i < TmpExpiredMapIds.Count; i++)
            {
                SessionsByMapId.Remove(TmpExpiredMapIds[i]);
            }

            TmpExpiredMapIds.Clear();
        }

        public static void ClearAll()
        {
            SessionsByMapId.Clear();
        }
    }
}

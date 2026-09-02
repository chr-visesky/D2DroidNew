using System;
using UnityEngine;

namespace D2droidNew.Rift
{
    public sealed class G2Session : MonoBehaviour
    {
        public const string CampSceneName = "G2RogueCamp";
        public const string RiftSceneName = "G2Rift";

        private static G2Session instance;
        private RiftRunStore store;

        public static string StorePathOverride { private get; set; }

        public static G2Session Instance
        {
            get
            {
                if (instance == null)
                {
                    var host = new GameObject("D2droidNew_G2_Session");
                    instance = host.AddComponent<G2Session>();
                    DontDestroyOnLoad(host);
                }
                return instance;
            }
        }

        public RiftRunState State { get; private set; }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
            store = new RiftRunStore(StorePathOverride);
            State = store.Load();
        }

        public RiftRunState StartOrResumeStandardRun()
        {
            if (State == null || State.phase == RiftRunPhase.Completed)
            {
                int seed = unchecked((int)(DateTime.UtcNow.Ticks ^ 0xD2D2A11));
                if (seed == 0)
                {
                    seed = 1;
                }
                State = RiftRunState.Create(seed);
            }
            Save();
            return State;
        }

        public void Save()
        {
            if (State != null)
            {
                store.Save(State);
            }
        }

        public void ClearCompletedRun()
        {
            if (State != null && State.phase == RiftRunPhase.Completed)
            {
                State = null;
                store.Delete();
            }
        }

        private void OnApplicationPause(bool pause)
        {
            if (pause)
            {
                Save();
            }
        }

        private void OnApplicationFocus(bool focus)
        {
            if (!focus)
            {
                Save();
            }
        }

        private void OnApplicationQuit()
        {
            Save();
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }
    }
}

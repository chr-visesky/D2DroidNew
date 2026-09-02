using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace D2droidNew.Rift
{
    public sealed class RiftRunStore
    {
        public const string SaveFileName = "g2-rift-run.json";

        private readonly string path;

        public RiftRunStore(string explicitPath = null)
        {
            path = string.IsNullOrWhiteSpace(explicitPath)
                ? Path.Combine(Application.persistentDataPath, SaveFileName)
                : explicitPath;
        }

        public string PathOnDisk => path;

        public bool Exists => File.Exists(path) || File.Exists(TemporaryPath) || File.Exists(BackupPath);

        public void Save(RiftRunState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            state.Checkpoint();
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string temporaryPath = TemporaryPath;
            string backupPath = BackupPath;
            using (var stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
            {
                writer.Write(JsonUtility.ToJson(state, true));
                writer.Flush();
                stream.Flush(true);
            }

            DeleteIfExists(backupPath);
            if (File.Exists(path)) File.Move(path, backupPath);
            File.Move(temporaryPath, path);
            DeleteIfExists(backupPath);
        }

        public RiftRunState Load()
        {
            string[] candidatePaths = { path, TemporaryPath, BackupPath };
            var candidates = new List<SaveCandidate>();
            var failures = new List<string>();
            foreach (string candidatePath in candidatePaths)
            {
                if (!File.Exists(candidatePath)) continue;
                try
                {
                    RiftRunState candidateState = JsonUtility.FromJson<RiftRunState>(File.ReadAllText(candidatePath));
                    if (candidateState == null)
                    {
                        throw new InvalidDataException("Save candidate deserialized to null.");
                    }
                    candidateState.Validate();
                    candidates.Add(new SaveCandidate(candidatePath, candidateState));
                }
                catch (Exception exception)
                {
                    failures.Add($"{candidatePath}: {exception.Message}");
                }
            }

            if (candidates.Count == 0)
            {
                if (failures.Count == 0) return null;
                throw new InvalidDataException(
                    "No valid Rift save candidate remains. " + string.Join(" | ", failures));
            }

            SaveCandidate selected = candidates
                .OrderByDescending(candidate => candidate.State.checkpointSequence)
                .ThenByDescending(candidate => candidate.State.updatedUtcTicks)
                .First();

            if (!string.Equals(selected.Path, path, StringComparison.OrdinalIgnoreCase))
            {
                // Keep the selected candidate in place until the repaired
                // primary is fully copied. Another load can retry after a
                // crash during recovery.
                File.Copy(selected.Path, path, true);
            }

            DeleteIfExists(TemporaryPath);
            DeleteIfExists(BackupPath);
            return selected.State;
        }

        public void Delete()
        {
            DeleteIfExists(path);
            DeleteIfExists(TemporaryPath);
            DeleteIfExists(BackupPath);
        }

        private string TemporaryPath => path + ".tmp";
        private string BackupPath => path + ".bak";

        private static void DeleteIfExists(string candidatePath)
        {
            if (File.Exists(candidatePath)) File.Delete(candidatePath);
        }

        private sealed class SaveCandidate
        {
            public SaveCandidate(string path, RiftRunState state)
            {
                Path = path;
                State = state;
            }

            public string Path { get; }
            public RiftRunState State { get; }
        }
    }
}

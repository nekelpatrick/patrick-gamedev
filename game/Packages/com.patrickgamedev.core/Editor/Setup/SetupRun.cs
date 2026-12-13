using System;
using System.Collections.Generic;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PatrickGamedev.Core.Editor
{
    public sealed class SetupRun : IDisposable
    {
        private readonly List<string> _failures = new List<string>();
        private bool _open = true;

        private SetupRun(string prefix, SetupRun parent)
        {
            Prefix = prefix ?? string.Empty;
            Parent = parent;
        }

        public string Prefix { get; private set; }

        public int Changes { get; private set; }

        public int Warnings { get; private set; }

        public bool IsOpen => _open;

        public IReadOnlyList<string> Failures => _failures;

        internal SetupRun Parent { get; }

        public static SetupRun Begin(string prefix)
        {
            var run = Open(prefix);
            run.Info("start");
            return run;
        }

        public static bool CanReplaceOpenScenes()
        {
            return Application.isBatchMode || EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        }

        public static int ChangesOnSecondRun(Action step)
        {
            step();
            using (var second = Open(SetupLog.Prefix))
            {
                step();
                return second.Changes;
            }
        }

        public bool Guard(string label, Action step)
        {
            var entry = SetupLog.Current;
            var errors = 0;
            string first = null;
            Application.LogCallback watch = (condition, stackTrace, type) =>
            {
                if (type == LogType.Error || type == LogType.Assert || type == LogType.Exception)
                {
                    if (errors == 0)
                    {
                        first = condition;
                    }
                    errors++;
                }
            };
            Application.logMessageReceived += watch;
            try
            {
                step();
            }
            catch (ExitGUIException)
            {
                SetupLog.Unwind(entry);
                throw;
            }
            catch (Exception exception)
            {
                SetupLog.Unwind(entry);
                _failures.Add(label);
                Debug.LogException(exception);
                Warn(label + " threw " + exception.GetType().Name + ": " + exception.Message);
                return false;
            }
            finally
            {
                Application.logMessageReceived -= watch;
            }
            SetupLog.Unwind(entry);
            if (errors > 0)
            {
                _failures.Add(label);
                Warn(label + " logged " + errors + " errors, the first: " + first);
                return false;
            }
            Info(label + " ok");
            return true;
        }

        public void End()
        {
            if (!_open)
            {
                throw new InvalidOperationException(Prefix + "the run already ended");
            }
            SetupLog.Unwind(this);
            Info("done, " + Changes + " changes, " + Warnings + " warnings");
            SetupLog.Close(this);
            if (_failures.Count > 0)
            {
                throw new InvalidOperationException(Prefix + "failed steps: " + string.Join(", ", _failures));
            }
        }

        public void Dispose()
        {
            SetupLog.Close(this);
        }

        internal void Count(int changes, int warnings)
        {
            Changes += changes;
            Warnings += warnings;
        }

        internal void Restart(string prefix)
        {
            Prefix = prefix ?? string.Empty;
            Changes = 0;
            Warnings = 0;
        }

        internal void MarkClosed()
        {
            _open = false;
        }

        private static SetupRun Open(string prefix)
        {
            var run = new SetupRun(prefix, SetupLog.Current);
            SetupLog.Open(run);
            return run;
        }

        private void Info(string message)
        {
            SetupLog.Write(LogType.Log, Prefix, message);
        }

        private void Warn(string message)
        {
            Count(0, 1);
            SetupLog.Write(LogType.Warning, Prefix, message);
        }
    }
}

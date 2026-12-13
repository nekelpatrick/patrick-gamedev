using System;
using System.Collections.Generic;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PatrickGamedev.Core.Editor
{
    public sealed class SetupRun
    {
        private readonly List<string> _failures = new List<string>();
        private readonly string _prefix;

        private SetupRun(string prefix)
        {
            _prefix = prefix;
        }

        public IReadOnlyList<string> Failures => _failures;

        public static SetupRun Begin(string prefix)
        {
            SetupLog.Reset(prefix);
            SetupLog.Info("start");
            return new SetupRun(SetupLog.Prefix);
        }

        public static bool CanReplaceOpenScenes()
        {
            return Application.isBatchMode || EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        }

        public static int ChangesOnSecondRun(Action step)
        {
            step();
            SetupLog.Reset(SetupLog.Prefix);
            step();
            return SetupLog.Changes;
        }

        public bool Guard(string label, Action step)
        {
            try
            {
                step();
                SetupLog.Info(label + " ok");
                return true;
            }
            catch (ExitGUIException)
            {
                throw;
            }
            catch (Exception exception)
            {
                _failures.Add(label);
                Debug.LogException(exception);
                SetupLog.Warn(label + " threw " + exception.GetType().Name + ": " + exception.Message);
                return false;
            }
        }

        public void End()
        {
            SetupLog.Info("done, " + SetupLog.Changes + " changes, " + SetupLog.Warnings + " warnings");
            if (_failures.Count > 0)
            {
                throw new InvalidOperationException(_prefix + "failed steps: " + string.Join(", ", _failures));
            }
        }
    }
}

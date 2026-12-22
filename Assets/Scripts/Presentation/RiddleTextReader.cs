using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Yarn.Unity;

namespace VampireService.Presentation
{
    // Pulls a riddle node's lines out of the Yarn project as plain text, without running dialogue.
    // Same approach as RiddleCardPresenter.ReadNodeBodyText; merge the two in the data refactor.
    public sealed class RiddleTextReader
    {
        private readonly YarnProject project;

        public RiddleTextReader(YarnProject project)
        {
            this.project = project;
        }

        public string Read(string nodeName)
        {
            if (project == null || Array.IndexOf(project.NodeNames, nodeName) < 0)
            {
                return $"[missing riddle: {nodeName}]";
            }

            var lines = new List<string>();

            foreach (string lineId in project.GetLineIDsForNodes(new[] { nodeName }))
            {
                string raw = project.baseLocalization.GetLocalizedString(lineId);
                if (string.IsNullOrEmpty(raw))
                {
                    continue;
                }

                // "Overlord: Where golden light meets golden leaves #emotion:Happy" -> the words only
                string text = Regex.Replace(raw, @"\s*#\S+", "");
                int colon = text.IndexOf(':');
                if (colon >= 0)
                {
                    text = text.Substring(colon + 1);
                }

                text = text.Trim();
                if (text.Length > 0)
                {
                    lines.Add(text);
                }
            }

            return string.Join("\n", lines);
        }
    }
}

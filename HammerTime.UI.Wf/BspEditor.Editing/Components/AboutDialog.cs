using System.Diagnostics;
using Sledge.BspEditor.Editing;
using UI.BspEditor.Editing.Components;
using System.Windows.Forms;
using Sledge.BspEditor.Documents;

namespace UI.BspEditor.Editing.Components
{
    public partial class AboutDialog : Form
    {
        public AboutDialog()
        {
            InitializeComponent();

            VersionLabel.Text = FileVersionInfo.GetVersionInfo(typeof (MapDocument).Assembly.Location).FileVersion;

            LTLink.Click += (s, e) => OpenSite("http://logic-and-trick.com");
            GithubLink.Click += (s, e) => OpenSite("https://github.com/Duude92/hammertime");
            GPLLink.Click += (s, e) => OpenSite("https://opensource.org/licenses/BSD-3-Clause");
            AJLink.Click += (s, e) => OpenSite("http://scrub-studios.com");
            TWHLLink.Click += (s, e) => OpenSite("https://twhl.info");
        }

        private void OpenSite(string url)
        {
            Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
        }
    }
}

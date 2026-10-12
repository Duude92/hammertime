using System.Drawing;
using System.Threading.Tasks;
using Sledge.Common.Shell.Context;

namespace Sledge.Common.Wf.Shell.Menu
{
    /// <summary>
    /// An item that is added to the shell's menu.
    /// </summary>
    public interface IMenuItem : Sledge.Common.Shell.Menu.IMenuItem
    {        
        /// <summary>
        /// The icon for the menu item. Can be null.
        /// </summary>
        Image Icon { get; }
       
    }
}

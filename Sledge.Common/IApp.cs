using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sledge.Common
{
    public interface IApp : IForm
    {
        public event EventHandler ApplicationExit;
        void Close();

    }
}

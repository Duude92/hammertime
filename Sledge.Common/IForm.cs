using System;

namespace Sledge.Common
{
    public interface IForm : IControl
    {
        void Close();
        public DialogResult ShowDialog();
        public event EventHandler ApplicationExit;
    }
}

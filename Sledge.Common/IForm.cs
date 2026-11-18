using System;
using System.Threading.Tasks;

namespace Sledge.Common
{
    public interface IForm : IControl
    {
        void Close();
        public DialogResult ShowDialog();

        public Task<DialogResult> ShowDialogAsync()
        {
            return Task.FromResult(ShowDialog());
        }
    }
}

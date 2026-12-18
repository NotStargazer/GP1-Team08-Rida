using UnityEngine;

namespace UI
{
    public interface IScreen
    {
        public void OnLoad(IUIRoot root);
    }
}
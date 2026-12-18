using UnityEngine;

namespace Utility
{
    public class RemoveOnPlay : MonoBehaviour
    {
        private void Awake()
        {
            Destroy(gameObject);
        }
    }
}
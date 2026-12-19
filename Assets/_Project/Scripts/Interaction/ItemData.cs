using UnityEngine;

namespace TheLastCall.Interaction
{
    [CreateAssetMenu(fileName = "Item_New", menuName = "TheLastCall/Item Data")]
    public class ItemData : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [TextArea(2, 6)]
        [SerializeField] private string description;

        public string Id => id;
        public string DisplayName => displayName;
        public string Description => description;
    }
}

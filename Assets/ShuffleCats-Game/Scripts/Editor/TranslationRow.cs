using System;
using UnityEngine;

namespace ShuffleCats.EditorTools
{
    // Keep serialized field names in the translation catalog and its rows aligned with the JSON keys.
    [Serializable]
    public class TranslationRow
    {
        [SerializeField]
        private string en;

        [SerializeField]
        private string ru;

        [SerializeField]
        private string tr;

        public string En { get => en; set => en = value; }

        public string Ru { get => ru; set => ru = value; }

        public string Tr { get => tr; set => tr = value; }
    }
}

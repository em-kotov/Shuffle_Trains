using System;
using UnityEngine;

namespace ShuffleCats.EditorTools
{
    [Serializable]
    public class TranslationCatalog
    {
        [SerializeField]
        private TranslationRow[] entries;

        public TranslationRow[] Entries { get => entries; set => entries = value; }
    }
}

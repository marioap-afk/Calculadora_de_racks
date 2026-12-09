using System;
using System.Collections.Generic;
using RackCad.Application.ProjectVariables;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// «Lo esencial» › «Peralte del poste» of a Selectivo of the drawing in the editor of the window (I-74, Proposal V5 §4): a field that a
    /// project variable or a formula can govern. Surface only: the editor does not offer it yet.
    /// </summary>
    public sealed class SelectiveLinkedFieldItem : ObservableObject
    {
        internal SelectiveLinkedFieldItem(string key, string label, string unit)
        {
            Key = key;
            Label = label;
            Unit = unit;
        }

        public string Key { get; }

        public string Label { get; }

        public string Unit { get; }

        public LinkedPropertyEditSession Session => null;

        public string Text => string.Empty;

        public string SourceText => string.Empty;

        public string ExpressionText => string.Empty;

        public string EffectiveText => string.Empty;

        public string Hint => string.Empty;

        public string Error => string.Empty;

        public bool IsReadOnly => true;

        public bool IsEditable => !IsReadOnly;

        public bool IsLinked => false;

        public bool CanUnlink => false;

        public bool IsPending => false;

        public string PendingText => null;

        public IReadOnlyList<LinkedPropertyOption> Options => Array.Empty<LinkedPropertyOption>();

        public void Type(string text)
        {
        }

        public bool CommitByEnter() => false;

        public bool CommitByLostFocus() => false;

        public bool Select(VariableId variable) => false;

        public bool Unlink() => false;

        public void Cancel()
        {
        }

        public void TextChangedInTheControl()
        {
        }

        public void CommittedInTheControl()
        {
        }

        public void RefusedInTheControl(string reason)
        {
        }

        public void CancelledInTheControl()
        {
        }
    }
}

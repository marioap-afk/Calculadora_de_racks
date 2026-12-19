using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using RackCad.Application.Expressions;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// A linkable field of a Selectivo of the drawing (and of a Dinámico: Lote 15, ADR-0064) in the editor of the window, in «Lo esencial» or in «Variante y medidas» of a family of
    /// the safety (I-74, Proposal V5 §4; Lote 02, V3 §4.1; Lote 03, V3 §4.3): a field that a literal, a project variable or a
    /// formula can govern. Its title and the words of its texts are the ones of <see cref="SelectiveLinkedPropertyLabels"/>, and the domain
    /// it says is the one its property declares (<see cref="LinkedPropertyDomains"/>). Its only authority of edition is a <see cref="LinkedPropertyEditSession"/> that
    /// lives here, in the view model, with the admission of the draft; the view attaches the same session to its
    /// <c>LinkedPropertyEditor</c> and forwards what the control did (<see cref="TextChangedInTheControl"/>,
    /// <see cref="CommittedInTheControl"/>, <see cref="RefusedInTheControl"/>), and the gestures of the view model go to the same session.
    /// <para>
    /// A confirmation the admission refuses changes nothing and leaves the text live: it is pending (<see cref="IsPending"/>), it counts for
    /// «Modificado» and it stops every write boundary with <see cref="PendingText"/>. Escape puts the committed text back without asking the
    /// admission. The item lives as long as its editor, and its type does not change in that life (the rule of I-73): a structural rack
    /// shows the peralte read only, with the peralte its post gives.
    /// </para>
    /// <para>
    /// The reason of a choice of the list is the one of that choice (I-74 Lote 02, AR-L02-21), never what a previous gesture left in the
    /// session: a variable out of the domain of the property is said with the reason of the session — for the peralte, with the text of the
    /// Lote 01 (<see cref="SelectiveDraftEditor.InvalidAllPostsPeralteText"/>, L-06) — and a refusal of the admission as it is. Telling a
    /// refusal opens no session and asks nothing of the other variables of the list (AR-L02-25): a choice of the view model is told from the
    /// gesture done, and a refusal the control forwards by the start of its own reason.
    /// </para>
    /// </summary>
    public sealed partial class SelectiveLinkedFieldItem : ObservableObject
    {
        // «=Rack.Frentes»: a reference of the rack, which this field does not take (the field only binds project variables).
        private static readonly Regex RackReference = new Regex(@"(?<![\p{L}\p{N}_])rack\s*\.", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        // The start of the reason LinkedPropertyEditSession.TrySelect gives to a variable out of the domain (AR-L02-25), and of no other reason
        // of the session.
        private const string OutOfTheDomainStart = "La variable «";

        private readonly PropertyId _property;
        private readonly LinkedPropertyAdmission _admission;
        private readonly Func<LinkedPropertyEditState, double, string> _write;
        private readonly Action _changed;
        private readonly Func<string> _unknownVariable;
        private readonly Func<string> _unlinkEach;
        private readonly Func<string, string> _optionLabel;
        private string _label;
        private LinkedPropertyEditSession _session;
        private LinkedPropertyOptionsResult _options;
        private (LinkedPropertyEditState State, double Effective)? _admitted;
        private string _refusedByAdmission;
        private string _error = string.Empty;
        private string _hint = string.Empty;
        private string _readOnlyReason;
        private bool _canUnlink;
        private double _effective;

        /// <param name="property">The property of the catalogue the field edits: its title and its domain.</param>
        /// <param name="key">The key of the field, the one of the literal field it takes the place of.</param>
        /// <param name="unit">Its unit.</param>
        /// <param name="committed">The committed state of the property in the draft.</param>
        /// <param name="options">The options and the authoring context of the property, from the accreditation of the read.</param>
        /// <param name="admission">The atomic admission of the draft (<c>SelectiveDraftEditor.AdmitLinked</c> of the property).</param>
        /// <param name="write">What a committed state does to the draft: null, or why it was not written.</param>
        /// <param name="changed">The text or the state changed: the editor measures «Modificado» again.</param>
        /// <param name="shortLabel">How its row calls the field; null = the title of its property.</param>
        /// <param name="unknownVariable">What the editor says of a variable that is not in the options (I-74 Lote 03); null = the text of always.</param>
        /// <param name="unlinkEach">«Desvincular» of a field of several elements (Lote 04): each one keeps the value it has; null = a field of one property.</param>
        /// <param name="optionLabel">The words of an option of a choice (Lote 07); null = its text.</param>
        internal SelectiveLinkedFieldItem(PropertyId property, string key, string unit, LinkedPropertyEditState committed, LinkedPropertyOptionsResult options,
            LinkedPropertyAdmission admission, Func<LinkedPropertyEditState, double, string> write, Action changed,
            string shortLabel = null, Func<string> unknownVariable = null, Func<string> unlinkEach = null, Func<string, string> optionLabel = null)
        {
            _property = property;
            Key = key;
            _label = LabelOf(property, shortLabel);
            _unknownVariable = unknownVariable;
            _unlinkEach = unlinkEach;
            _optionLabel = optionLabel;
            Unit = unit;
            _options = options ?? throw new ArgumentNullException(nameof(options));
            _admission = admission ?? throw new ArgumentNullException(nameof(admission));
            _write = write ?? throw new ArgumentNullException(nameof(write));
            _changed = changed ?? (() => { });
            _session = NewSession(committed);
        }

        public string Key { get; }

        /// <summary>What the field is called: <see cref="LabelOf"/>.</summary>
        public string Label => _label;

        /// <summary>The row calls the field otherwise now: «· lado A» when the rack comes to have a side B (I-74 Lote 17).</summary>
        internal void Rename(string shortLabel)
        {
            if (SetProperty(ref _label, LabelOf(_property, shortLabel), nameof(Label))) OnPropertyChanged(nameof(NamedLabel));
        }

        /// <summary>
        /// A number by hand the draft refuses stays written, with the reason, as one its admission refuses: the admission of a Dinámico and a Push
        /// Back does not try it on a copy of the whole rack first, which doubled what every number took (I-74 Lote 17).
        /// </summary>
        internal bool KeepsRefusedText { get; init; }

        /// <summary>
        /// How the messages and the screen reader name the field: its <see cref="Label"/>; a yes/no, whose row only says «Variable Sí/No»
        /// beside its box (I-74 Lote 06), by the title of its property, so nine fields are not called the same.
        /// </summary>
        public string NamedLabel => IsYesNo || IsChoice ? SelectiveLinkedPropertyLabels.Title(_property) ?? Label : Label;

        /// <summary>What the field takes, as its tooltip says it (a yes/no takes a condition: I-74 Lote 22; a choice, only a variable of its list: Lote 07).</summary>
        public string EditorToolTip => IsYesNo
            ? "Escribe Sí o No, o «=» y una condición: =ALTO > 200, o el nombre de una variable Sí/No. Enter confirma; Escape cancela."
            : IsChoice ? "Escribe «=» y el nombre de una variable de la lista «" + ListName + "», o elígela en la lista. Enter confirma; Escape cancela."
            : "Escribe un número, o «=» para gobernarlo con una variable de proyecto o una fórmula. Enter confirma; Escape cancela.";

        // «Larguero», «Variante de tope»: the list of a choice (Lote 07).
        private string ListName => SelectiveLinkedPropertyLabels.ListName(_property) ?? Label;

        /// <summary>The short label of the row, else the title of its property in <see cref="SelectiveLinkedPropertyLabels"/>, else its token.</summary>
        /// <summary>The property, or the measure of the elements, the field links.</summary>
        internal PropertyId Property => _property;

        internal static string LabelOf(PropertyId property, string shortLabel) => shortLabel ?? SelectiveLinkedPropertyLabels.Title(property) ?? property.ToString();

        public string Unit { get; }

        /// <summary>The session of the field: the view attaches it to its control, and attaches it again when this one changes.</summary>
        public LinkedPropertyEditSession Session => _session;

        /// <summary>The text of the field as it stands, committed or not.</summary>
        public string Text => _session.Text;

        /// <summary>The text of the committed state.</summary>
        internal string CommittedText => _session.DisplayOf(_session.Committed);

        /// <summary>What governs the property: «Literal», «Variable de proyecto «A»» or «Fórmula».</summary>
        public string SourceText
        {
            get
            {
                var committed = _session.Committed;
                if (committed.VariesLinked) return "Varía: hay valores con una variable o una fórmula";
                if (committed.IsExpression) return "Fórmula";
                if (!committed.IsReference) return "Literal";
                var name = NameOf(committed.Source.VariableId);
                return string.IsNullOrWhiteSpace(name) ? "Variable de proyecto" : "Variable de proyecto «" + name.Trim() + "»";
            }
        }

        /// <summary>The reference or the formula that governs it, as it is written («=A», «=A * 1.5»); empty for a literal.</summary>
        public string ExpressionText => _session.Committed.Source.Kind == LinkedPropertySourceKind.Literal ? string.Empty : _session.DisplayOf(_session.Committed);

        /// <summary>The value in force of the property in the draft, with its unit.</summary>
        public string EffectiveText => _session.Committed.IsVaried ? string.Empty
            : _options.Domain == LinkedPropertyDomain.YesNo ? VariableTypes.YesNoText(_effective) ?? string.Empty // I-74 Lote 06
            : IsChoice ? (ChoiceCodes.TextOf(_effective) is { } option ? _optionLabel?.Invoke(option) ?? option : string.Empty) // I-74 Lote 07
            : _options.AuthoringContext is { EmptyIsAutomatic: true } optional && _effective == optional.AutomaticValue ? "automático"
            : _effective.ToString(_options.AuthoringContext?.NumberFormat ?? "0.###", CultureInfo.InvariantCulture) + (string.IsNullOrEmpty(Unit) ? string.Empty : " " + Unit);

        public string Hint => _hint;

        /// <summary>The field of a yes/no (I-74 Lote 06, ADR-0058): it sits beside its box.</summary>
        internal bool IsYesNo => _options.Domain == LinkedPropertyDomain.YesNo;

        /// <summary>The field of a choice (I-74 Lote 07, ADR-0059): it sits beside its list.</summary>
        internal bool IsChoice => _options.Domain == LinkedPropertyDomain.Choice;

        /// <summary>A variable or a formula governs it now (as committed).</summary>
        internal bool IsGoverned => _session.Committed.Source.Kind != LinkedPropertySourceKind.Literal;

        /// <summary>Why the last gesture was not committed; empty when it was.</summary>
        public string Error => _error;

        /// <summary>The field cannot be written now: AutoCAD writes the rack, the rack is read only, or its post gives the peralte.</summary>
        public bool IsReadOnly => _readOnlyReason != null;

        public bool IsEditable => !IsReadOnly;

        /// <summary>A project variable or a formula governs the property.</summary>
        public bool IsLinked => _session.Committed.Source.Kind != LinkedPropertySourceKind.Literal;

        /// <summary>The lines of the source and of the value in force are shown: always for the whole rack and a family, with a link for an element.</summary>
        public bool ShowsSource => (!Folds && _unlinkEach == null) || IsLinked || _session.Committed.VariesLinked;

        /// <summary>«el vínculo del saque del tope a «X»», for the question of «Sin variante»; null when it is not linked.</summary>
        internal string LossText
        {
            get
            {
                if (!IsLinked) return null;
                var what = SelectiveLinkedPropertyLabels.WithArticle(_property) ?? "«" + NamedLabel + "»";
                var name = _session.Committed.IsReference ? NameOf(_session.Committed.Source.VariableId) : null;
                return "el vínculo " + (what.StartsWith("el ", StringComparison.Ordinal) ? "d" : "de ") + what + " a «"
                       + (string.IsNullOrWhiteSpace(name) ? ExpressionText : name.Trim()) + "»";
            }
        }

        /// <summary>«Desvincular» is offered.</summary>
        public bool CanUnlink => (IsEditable || _canUnlink) && (IsLinked || _session.Committed.VariesLinked);

        /// <summary>
        /// The name of automation of «Desvincular» (L02-OVP-01; L-03, Proposal V3 §4.5): the property it unlinks, in the words of the one table of
        /// labels, «Desvincular la holgura horizontal»; the peralte keeps the one of the Lote 01 (L-06).
        /// </summary>
        public string UnlinkName => _property == ProjectPropertyIds.SelectivePostPeralte
            ? "Desvincular el peralte del poste"
            : "Desvincular " + WithArticle();

        /// <summary>
        /// The tooltip of «Desvincular» (L02-OVP-01): the property becomes a number, the value in force, in full, «La holgura horizontal queda
        /// como un número: …»; the peralte keeps the one of the Lote 01 (L-06).
        /// </summary>
        public string UnlinkToolTip => _property == ProjectPropertyIds.SelectivePostPeralte
            ? "El peralte queda como un número: el valor en vigor, completo."
            : _options.AuthoringContext?.UnlinksToAutomatic == true
                ? (_session.Committed.VariesLinked ? "Cada valor vinculado vuelve a quedar en automático." : Capitalized(WithArticle()) + " vuelve a quedar en automático.") // I-74 Lote 16
            : _session.Committed.VariesLinked ? (IsChoice ? "Cada elección vinculada se queda con la opción que tiene ahora." : "Cada valor vinculado queda como un número: el que tiene en vigor, completo.")
            : IsChoice ? Capitalized(WithArticle()) + " se queda con la opción que tiene ahora." // I-74 Lote 07
            : Capitalized(WithArticle()) + " queda como un número: el valor en vigor, completo.";

        /// <summary>The text is not confirmed: it counts for «Modificado» and stops every write of the editor.</summary>
        public bool IsPending => _session.IsDirty;

        /// <summary>
        /// What a write boundary says while the text is live: «<Título>: » + why (I-74 Lote 02, Proposal V3 §4.1, «Peralte del poste: » for
        /// the peralte as in the Lote 01); null when nothing is pending.
        /// </summary>
        public string PendingText
        {
            get
            {
                if (!_session.IsDirty) return null;
                var stage = _session.TryStage();
                return stage.Outcome == LinkedPropertyStageOutcome.Blocked ? NamedLabel + ": " + stage.Error : null;
            }
        }

        /// <summary>The variables the field can be bound to, as Application accredited them (two of the same name are told apart).</summary>
        public IReadOnlyList<LinkedPropertyOption> Options => _options.Options ?? Array.Empty<LinkedPropertyOption>();

        /// <summary>The options of the last read, with the names its formulas are written with (I-74 Lote 05: what a template saves).</summary>
        internal LinkedPropertyOptionsResult OptionsResult => _options;

        // ------------------------------------------------------------------ the gestures of the view model (the same session as the control)

        public void Type(string text)
        {
            if (IsReadOnly) return;
            _session.Type(text);
            TextChangedInTheControl();
        }

        /// <summary>Enter: a literal, a reference or a formula is committed, or the field says why not and the text stays live.</summary>
        public bool CommitByEnter()
        {
            if (Refuse()) return false;
            return Conclude(_session.TryCommitByEnter(out var error), error);
        }

        /// <summary>The field lost the focus: only a literal over a literal is committed; another source stays pending.</summary>
        public bool CommitByLostFocus()
        {
            if (Refuse()) return false;
            return Conclude(_session.TryCommitByLostFocus(out var error), error);
        }

        /// <summary>A variable of the list, by its identity.</summary>
        public bool Select(VariableId variable)
        {
            if (Refuse()) return false;
            var committed = _session.TrySelect(variable, out var error);
            return Conclude(committed, error, choice: true, byTheDomain: !committed && IsOutOfTheDomain(variable));
        }

        /// <summary>«Desvincular»: a healthy source becomes a literal of its full effective value; a broken one is refused (the repair).</summary>
        public bool Unlink()
        {
            if (!_canUnlink && Refuse()) return false;
            if (_session.Committed.VariesLinked)
            {
                var refusal = _unlinkEach();
                SetError(refusal);
                _changed();
                return refusal == null;
            }

            return Conclude(_session.TryUnlink(out var error), error, typed: false);
        }

        /// <summary>Escape: the committed text again, with no admission asked.</summary>
        public void Cancel()
        {
            _session.Cancel();
            CancelledInTheControl();
        }

        // ------------------------------------------------------------------ what the control did (the view forwards it)

        /// <summary>The text of the control changed (the control already typed it in the session).</summary>
        public void TextChangedInTheControl()
        {
            SetError(string.Empty);
            RaiseText();
            _changed();
        }

        /// <summary>The control committed a gesture: the draft takes the state, or the field goes back to what the draft holds.</summary>
        public void CommittedInTheControl() => Conclude(true, null);

        /// <summary>The control refused a gesture, with the reason of the session.</summary>
        public void RefusedInTheControl(string reason) => Conclude(false, reason, byTheDomain: IsTheReasonOfAChoiceOutOfTheDomain(reason));

        /// <summary>The control put the committed text back (Escape).</summary>
        public void CancelledInTheControl()
        {
            _opened = false; // I-74 Lote 23
            SetError(string.Empty);
            RaiseText();
            _changed();
        }

        // ------------------------------------------------------------------ the editor

        /// <summary>
        /// The draft was recomposed, or its state changed: the field shows its effective value, its hint and whether it can be written.
        /// When the draft holds another state than the session committed (a change of the type of cabecera, a load), the session is
        /// opened again over it; a live text survives that.
        /// </summary>
        /// <param name="canUnlink">«Desvincular» stays where the value is not written («Claro debajo» in N1): a link is always undone where it is seen.</param>
        internal void Refresh(LinkedPropertyEditState current, double effective, string hint, string readOnlyReason, bool canUnlink = false)
        {
            _canUnlink = canUnlink;
            var wasReadOnly = IsReadOnly;
            _effective = effective;
            _hint = hint ?? string.Empty;
            _readOnlyReason = readOnlyReason;
            if (current != null && !Equals(_session.Committed, current)) Reopen(current, keepText: true);

            OnPropertyChanged(nameof(EffectiveText));
            OnPropertyChanged(nameof(Hint));
            if (wasReadOnly != IsReadOnly)
            {
                OnPropertyChanged(nameof(IsReadOnly));
                OnPropertyChanged(nameof(IsEditable));
            }

            OnPropertyChanged(nameof(CanUnlink));
            RaiseFold();
        }

        /// <summary>
        /// A new session over <paramref name="committed"/>, with new options when they come (a confirmed read: a variable renamed shows its
        /// new name). The live text and the error are dropped: «Descartar» and a confirmed write start the field again.
        /// </summary>
        internal void Reset(LinkedPropertyEditState committed, LinkedPropertyOptionsResult options = null)
        {
            if (options != null && options.IsUsable) _options = options;
            _opened = false;
            SetError(string.Empty);
            Reopen(committed ?? _session.Committed, keepText: false);
        }

        /// <summary>
        /// I-74 Lote 25: <see cref="TakeOptions"/>, unless the new options would leave the committed link without the value it gives now (its
        /// variable is gone, or its formula no longer evaluates). Then the field keeps the options it has, so «Desvincular» still leaves the number it
        /// shows (CD-L03-O1, the way to go on when «Duplicar» refuses a variable that is gone). False when it kept them.
        /// </summary>
        internal bool TakeOptionsKeepingTheValue(LinkedPropertyOptionsResult options)
        {
            if (options?.IsUsable != true) return false;
            var committed = _session.Committed;
            if (committed.Source.Kind != LinkedPropertySourceKind.Literal && _session.TryGetEffectiveValue(out _)
                && !new LinkedPropertyEditSession(committed, options.Options, options.AuthoringContext).TryGetEffectiveValue(out _))
            {
                return false;
            }

            TakeOptions(options);
            return true;
        }

        /// <summary>The variables were read again (I-74 Lote 15): the field offers the ones of now, and a text that was not confirmed stays.</summary>
        internal void TakeOptions(LinkedPropertyOptionsResult options)
        {
            if (options?.IsUsable != true) return;
            _options = options;
            SetError(string.Empty);
            Reopen(_session.Committed, keepText: true);
        }

        // ------------------------------------------------------------------ internals

        private LinkedPropertyEditSession NewSession(LinkedPropertyEditState committed)
        {
            _admitted = null;
            _refusedByAdmission = null;
            return new LinkedPropertyEditSession(committed ?? throw new ArgumentNullException(nameof(committed)), _options.Options, _options.AuthoringContext)
            {
                Admission = Admit,
            };
        }

        // The admission is asked once per confirmation; what it admitted is what the draft takes, with the same effective value, and what it
        // refused is the reason of that gesture, which the field says as it is.
        private string Admit(LinkedPropertyEditState candidate, double effective)
        {
            var reason = _admission(candidate, effective);
            if (reason == null) _admitted = (candidate, effective);
            _refusedByAdmission = reason;
            return reason;
        }

        private void Reopen(LinkedPropertyEditState committed, bool keepText) => Reopen(committed, keepText && _session.IsDirty ? _session.Text : null);

        private void Reopen(LinkedPropertyEditState committed, string live)
        {
            _session = NewSession(committed);
            if (live != null) _session.Type(live);
            OnPropertyChanged(nameof(Session));
            RaiseText();
        }

        private bool Refuse()
        {
            if (!IsReadOnly) return false;
            SetError(_readOnlyReason);
            return true;
        }

        // After a gesture: a committed state goes to the draft (atomically: a refusal of the draft puts the field back on what the draft
        // holds, with the reason); a refusal is said as RefusalText says it and the text stays live. A choice of the view model says so
        // (choice), and whether the domain refused it (byTheDomain); the control does not say which gesture it refused. Only a text somebody
        // typed stays written when the draft refuses it: «Desvincular» types none.
        private bool Conclude(bool committed, string error, bool choice = false, bool byTheDomain = false, bool typed = true)
        {
            var byTheAdmission = error != null && ReferenceEquals(error, _refusedByAdmission);
            _refusedByAdmission = null;
            if (!committed)
            {
                SetError(RefusalText(error, choice, byTheAdmission, byTheDomain));
                RaiseText();
                _changed();
                return false;
            }

            var state = _session.Committed;
            var effective = _admitted.HasValue && ReferenceEquals(_admitted.Value.State, state) ? _admitted.Value.Effective : Effective();
            _admitted = null;
            var written = typed && KeepsRefusedText && !state.IsReference && !state.IsExpression ? _session.DisplayOf(state) : null;
            var refusal = _write(state, effective);
            if (refusal != null && written != null && !Equals(_session.Committed, state)) Reopen(_session.Committed, written);
            SetError(refusal ?? string.Empty);
            if (refusal == null) _opened = false; // I-74 Lote 23: from here the field is in sight only with a variable
            RaiseText();
            _changed();
            return refusal == null;
        }

        private double Effective() => _session.TryGetEffectiveValue(out var value) ? value : _effective;

        // What the field says of a refusal (I-74 Lote 02, AR-L02-21). A variable of the list out of the domain of the property: the reason of
        // the session, «La variable «X» vale -1: …», and for the peralte the text of the Lote 01 (L-06). The reason of a choice and the one of
        // the admission go as they are: a diagnostic or a text that a previous gesture left in the session is never the reason of this one.
        // The other reasons of the session go in the words of this field.
        private string RefusalText(string error, bool choice, bool byTheAdmission, bool byTheDomain)
        {
            if (string.IsNullOrWhiteSpace(error)) return string.Empty;
            if (byTheDomain)
                return _property == ProjectPropertyIds.SelectivePostPeralte ? SelectiveDraftEditor.InvalidAllPostsPeralteText : error;
            return choice || byTheAdmission ? error : Words(error);
        }

        // A choice of the view model the session refused was refused by the domain when the variable is one of the list that the domain of
        // the accreditation does not accept (AR-L02-25): LinkedPropertyEditSession.TrySelect asks the domain right after finding the variable,
        // and the variable that is already the committed reference is no refusal (it answers true). Told from the gesture already done:
        // no other session is asked.
        private bool IsOutOfTheDomain(VariableId variable)
        {
            foreach (var option in Options)
            {
                if (option.VariableId.Equals(variable)) return !LinkedPropertyDomains.Accepts(_options.AuthoringContext.Domain, option.LiteralValue);
            }

            return false;
        }

        // The control does not say which gesture it refused: a refusal by the domain is told by its own reason, in O(1) (AR-L02-25, R3). Only
        // LinkedPropertyEditSession.TrySelect gives a reason that starts «La variable «» (its branch of the domain, OutOfDomainMessage; no
        // reason of an Enter, a lost focus or «Desvincular» starts so: the guard of the sources of SelectiveHolguraLinkTests holds it), and the
        // admission, which could say anything, is told apart by its identity. Nothing is asked of the other variables.
        private bool IsTheReasonOfAChoiceOutOfTheDomain(string reason)
            => !string.IsNullOrEmpty(reason) && reason.StartsWith(OutOfTheDomainStart, StringComparison.Ordinal) && !ReferenceEquals(reason, _refusedByAdmission);

        // «La fórmula no da un peralte válido: debe ser un número mayor que cero.» or «… una holgura horizontal válida: … mayor o igual que
        // cero.»: the indefinite form and the gender of the table, and the domain the property declares (I-74 Lote 02, Proposal V3 §4.1).
        private string OutOfDomainText()
        {
            var what = SelectiveLinkedPropertyLabels.Indefinite(_property) ?? "un valor";
            var valid = SelectiveLinkedPropertyLabels.IsFeminine(_property) ? " válida" : " válido";
            return "La fórmula no da " + what + valid + ": " + LinkedPropertyDomains.Requirement(_options.Domain);
        }

        // The reasons of the session, in the words of this field: a comma, a reference of the rack and a dependency with no value are named;
        // the reasons of the admission and of «Desvincular» go as they are.
        private string Words(string error)
        {
            if (string.IsNullOrWhiteSpace(error)) return string.Empty;
            var text = (_session.Text ?? string.Empty).Trim();
            var diagnostics = _session.Diagnostics;
            if (diagnostics.Count > 0)
            {
                if (RackReference.IsMatch(text))
                    return "Las referencias «Rack.…» no se admiten: " + (SelectiveLinkedPropertyLabels.WithArticle(_property) ?? Label)
                           + " solo se vincula a variables de proyecto.";
                var first = diagnostics[0];
                if (first.Words != null) return first.Words; // what is wrong with a condition, as the page «Variables» says it (I-74 Lote 22)
                switch (first.Code)
                {
                    case LinkedPropertyEditDiagnosticCode.DependencyFailed:
                        var failed = NameOf(first.FailedSymbol);
                        return string.IsNullOrWhiteSpace(failed)
                            ? "La fórmula depende de una variable que no tiene un valor válido: corrígela en «Variables»."
                            : "La fórmula depende de «" + failed.Trim() + "», que no tiene un valor válido: corrígela en «Variables».";
                    case LinkedPropertyEditDiagnosticCode.UnknownSymbol:
                        return _unknownVariable?.Invoke()
                               ?? (IsYesNo ? NoSuchYesNoText
                                   : IsChoice ? "Ese nombre no es de una variable de la lista «" + ListName + "» del dibujo: elige una de la lista."
                                   : "La fórmula nombra una variable que no existe: elige una de la lista.");
                    case LinkedPropertyEditDiagnosticCode.AmbiguousName:
                        return "Hay más de una variable con ese nombre: elígela en la lista.";
                    case LinkedPropertyEditDiagnosticCode.ResourceLimit:
                        return "La fórmula es demasiado grande.";
                    case LinkedPropertyEditDiagnosticCode.OnlyAVariable: // I-74 Lote 07 (ADR-0059)
                        return OnlyAVariableChoiceText;
                    case LinkedPropertyEditDiagnosticCode.OtherType: // I-74 Lote 08 (ADR-0060 §2)
                        return OtherTypeText;
                    case LinkedPropertyEditDiagnosticCode.NoUnit: // I-74 Lote 26 (ADR-0080)
                        return LinkedPropertyEditSession.NoUnitMessage;
                    case LinkedPropertyEditDiagnosticCode.Domain:
                    case LinkedPropertyEditDiagnosticCode.Evaluation:
                        return OutOfDomainText();
                    default:
                        return "La fórmula no es válida: revisa lo escrito.";
                }
            }

            if (error == LinkedPropertyEditSession.ZeroIsNotEmptyMessage || error == LinkedPropertyEditSession.NegativeIsNotEmptyMessage || error == LinkedPropertyEditSession.YesNoLiteralMessage
                || error == LinkedPropertyEditSession.ChoiceLiteralMessage) return error;
            if (_session.Draft == LinkedPropertyDraftKind.InvalidDraft && ProjectVariableUnits.WritesAUnit(text))
                return _session.UnitMessage(text); // a count has no unit, and a measure says what is wrong in «3[M]» (I-74 Lote 26)
            if (_session.Draft == LinkedPropertyDraftKind.InvalidDraft)
                return "«" + text + "» no es un número válido" + (text.IndexOf(',') >= 0 ? ": usa punto decimal." : ".");

            return error;
        }

        /// <summary>A choice with a formula or a number after «=» (I-74 Lote 07, ADR-0059 §3).</summary>
        public const string OnlyAVariableChoiceText = "Una elección solo se vincula a una variable de su lista: escribe «=» y su nombre, o elígela en la lista.";

        /// <summary>The name alone of a variable this field does not take (I-74 Lote 08, ADR-0060 §2; since the Lote 26 a number takes any number, ADR-0080).</summary>
        public const string OtherTypeText = "Esa variable es de otro tipo: este campo solo se vincula a una de la lista.";

        /// <summary>A yes/no names a variable that does not exist, or one of a list or a text (I-74 Lote 06; its conditions, Lote 22).</summary>
        public const string NoSuchYesNoText = "Ese nombre no es de una variable que pueda ir en una condición: elige una Sí/No de la lista, o compara una longitud o un número, por ejemplo =ALTO > 200.";

        private string NameOf(VariableId variable)
        {
            var option = Options.FirstOrDefault(o => o.VariableId.Equals(variable));
            if (option != null) return option.Name;
            return _options.AuthoringContext?.Symbols.FirstOrDefault(s => s.VariableId.Equals(variable))?.Name;
        }

        private string NameOf(SymbolId symbol)
        {
            if (symbol == null) return null;
            return _options.AuthoringContext?.Symbols.FirstOrDefault(s => SymbolId.ProjectVariable(s.VariableId.Value).Equals(symbol))?.Name
                   ?? Options.FirstOrDefault(o => SymbolId.ProjectVariable(o.VariableId.Value).Equals(symbol))?.Name;
        }

        // «la holgura horizontal»: the property with its article, from the one table of labels (its title when the table does not name it).
        private string WithArticle() => SelectiveLinkedPropertyLabels.WithArticle(_property) ?? Label;

        private static string Capitalized(string text)
            => string.IsNullOrEmpty(text) ? text ?? string.Empty : char.ToUpperInvariant(text[0]) + text.Substring(1);

        private void SetError(string value)
        {
            value ??= string.Empty;
            if (string.Equals(_error, value, StringComparison.Ordinal)) return;
            _error = value;
            OnPropertyChanged(nameof(Error));
        }

        private void RaiseText()
        {
            OnPropertyChanged(nameof(Text));
            OnPropertyChanged(nameof(SourceText));
            OnPropertyChanged(nameof(ExpressionText));
            OnPropertyChanged(nameof(IsPending));
            OnPropertyChanged(nameof(PendingText));
            OnPropertyChanged(nameof(IsLinked));
            OnPropertyChanged(nameof(ShowsSource));
            OnPropertyChanged(nameof(EffectiveText));
            OnPropertyChanged(nameof(UnlinkToolTip));
            OnPropertyChanged(nameof(CanUnlink));
            RaiseFold();
        }
    }
}

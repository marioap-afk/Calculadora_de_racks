using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;
using static RackCad.UI.VentanaRackCad.SteelColumnPageViewModel;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// The tab «Uniones» (D-82 to D-84): what the column and the beam have to be joined, whether it agrees and, when it does not, the ways of making it agree, with what each one would change in
    /// each piece. Nothing changes until the proposal is applied; it has no measures of its own, which are of the pieces.
    /// </summary>
    public sealed partial class SteelFramePageViewModel
    {
        /// <summary>Where the change of a proposal stays.</summary>
        private enum Destination
        {
            OnlyHere,
            NewTemplates,
            Templates,
        }

        private SteelFrameCheck _check; // null while the frame has errors
        private bool _isRight; // the joint shown, when they are two
        private int _fix; // the proposal chosen
        private SteelFrameJointKind? _kind; // the joint chosen for both pieces
        private Destination _destination;
        private string _newColumn; // the name for its new template; null while it is not written
        private string _newBeam;
        private string _done; // what the last proposal did
        private (SteelFrameCheck Check, bool IsRight, SteelFrameJointKind? Kind, IReadOnlyList<SteelFrameFix> Fixes) _fixes;
        private (SteelFrameFix Fix, SteelFrameCheck Check) _after;

        /// <summary>The joints there is something to say of: one, when both are the same.</summary>
        private IReadOnlyList<bool> JointsShown => _check.AreEqual ? new[] { false } : new[] { false, true };

        private bool IsRightShown => _isRight && !_check.AreEqual;

        private SteelFrameJoint JointShown => _check?.At(IsRightShown);

        /// <summary>The tab shows a joint that does not agree beside the same one with a proposal.</summary>
        public bool IsProposing => _tab == SteelFramePageTab.Joints && PieceShown == null && JointShown is { Fits: false } && AfterNow != null;

        // Another content is other proposals.
        private void ForgetFix() => (_fix, _kind, _destination, _newColumn, _newBeam) = (0, null, Destination.OnlyHere, null, null);

        private IReadOnlyList<SteelFrameFix> FixesNow()
        {
            if (!ReferenceEquals(_fixes.Check, _check) || _fixes.IsRight != IsRightShown || _fixes.Kind != _kind) _fixes = (_check, IsRightShown, _kind, SteelFrameFixes.Of(_check, IsRightShown, _catalog, _kind));
            return _fixes.Fixes;
        }

        private SteelFrameFix FixNow => FixesNow() is { Count: > 0 } fixes ? fixes[Math.Min(_fix, fixes.Count - 1)] : null;

        /// <summary>The frame with the proposal chosen.</summary>
        private SteelFrameCheck AfterNow
        {
            get
            {
                if (FixNow is not { } fix) return null;
                if (!ReferenceEquals(_after.Fix, fix)) _after = (fix, SteelFrameParts.Of(fix.Frame, _catalog) is { } parts ? new SteelFrameCheck(parts) : null);
                return _after.Check;
            }
        }

        private static string SideText(bool isRight) => isRight ? "B, la derecha" : "A, la izquierda";

        private SteelFrameState StateOf(bool isRight, bool hasButton)
        {
            var joint = _check.At(isRight);
            var name = _check.AreEqual ? "Las dos uniones" : "La unión " + Letter(isRight);
            return new SteelFrameState(name + ": " + Lower(joint.Title), joint.Why, joint.Fits, !hasButton ? null : new MezzanineButton(name + ": ver", joint.Fits ? "Ver" : "Ver la propuesta", () =>
            {
                _isRight = isRight;
                Tab = SteelFramePageTab.Joints;
            }));
        }

        private IEnumerable<MezzanineBlock> JointBlocks()
        {
            if (_check == null)
            {
                yield return new MezzanineNote(FixFirstText);
                yield break;
            }

            var (isBoth, isRight) = (_check.AreEqual, IsRightShown);
            if (isBoth) yield return new MezzanineNote("Las dos son iguales: se revisan y se arreglan juntas.");
            else
                yield return new MezzanineFields(new MezzanineButtons(new[] { false, true }.Select(one => new MezzanineButton("Unión " + Letter(one), SideText(one) + (_check.At(one).Fits ? " ✓" : " !"), () =>
                {
                    _isRight = one;
                    ForgetFix();
                    _done = null;
                    Refresh();
                }, isPressed: () => _isRight == one)).ToArray()).With("Unión", Whole));
            if (_done != null) yield return new SteelFrameDone(_done, new MezzanineButton("Deshacer lo que se aplicó", "Deshacer", Undo, () => CanUndo));
            yield return StateOf(isRight, hasButton: false);
            foreach (var block in _check.At(isRight).Fits ? FittingBlocks(isRight) : ProposalBlocks(isBoth, isRight)) yield return block;
        }

        private MezzanineBlock Openers(bool isRight) => Buttons(new MezzanineButton("Abrir la columna de la unión", "Abrir la columna", () => OpenPiece(ColumnPieceOf(isRight))),
            new MezzanineButton("Abrir la viga de la unión", "Abrir la viga", () => OpenPiece(SteelFramePiece.Beam)));

        private IEnumerable<MezzanineBlock> FittingBlocks(bool isRight)
        {
            static MezzanineBlock Lines(IReadOnlyList<SteelFrameLine> lines) => new SteelFrameLines(lines.Count == 0 ? new[] { new SteelFrameListLine(SteelFrameLineKind.Missing, "Nada") } : lines.Select(line => new SteelFrameListLine(SteelFrameLineKind.Has, line.Said)));
            yield return Title("Lo que trae la columna");
            yield return Lines(SteelFramePieces.OfColumn(_parts.SideAt(isRight)));
            yield return Title("Lo que trae la viga en esa punta");
            yield return Lines(SteelFramePieces.OfBeam(_parts, isRight, _catalog));
            yield return Openers(isRight);
            yield return new MezzanineNote("Aquí no hay medidas que llenar: lo de la unión es de la columna y de la viga. Para cambiarlo, abre la pieza; al volver, el marco revisa otra vez.");
        }

        private IEnumerable<MezzanineBlock> ProposalBlocks(bool isBoth, bool isRight)
        {
            var fixes = FixesNow();
            if (FixNow is not { } fix || AfterNow is not { } after)
            {
                yield return new MezzanineNote("RackCad no tiene una propuesta para estas dos piezas: ábrelas y arréglalo ahí.");
                yield return Openers(isRight);
                yield break;
            }

            var ways = new List<MezzanineBlock>
            {
                new SteelFrameChoices(fixes.Select((one, at) => new SteelFrameChoice("Cómo se arregla", one.Header, one.Text + ".", () => ReferenceEquals(FixNow, one), () =>
                {
                    _fix = at;
                    Refresh();
                }, at == 0 && one.Kind == null ? "recomendada" : string.Empty))),
            };
            if (fix.Kind is { } kind)
            {
                ways.Add(new MezzanineFields(MezzanineList.Of("Unión para las dos piezas", SteelFrameFixes.KindsFor(_check, isRight, _catalog).Select(one => (one, SteelFrameJoints.LabelOf(one))), () => new[] { kind }, one =>
                {
                    _kind = one;
                    Refresh();
                }).With("Unión", InCard)));
                ways.Add(new MezzanineNote(SteelFrameJoints.HintOf(kind)));
            }

            yield return new SteelFrameCard("Cómo se arregla", ways);

            static MezzanineBlock Changes(SteelFrameChange change, bool areTwo) => new SteelFrameLines(change.IsEmpty ? new[] { new SteelFrameListLine(SteelFrameLineKind.Has, areTwo ? "Se quedan como están" : "Se queda como está") }
                : change.Added.Select(line => new SteelFrameListLine(SteelFrameLineKind.Added, line.Said)).Concat(change.Removed.Select(line => new SteelFrameListLine(SteelFrameLineKind.Removed, line.Said)))
                .Concat(change.Moved.Select(line => new SteelFrameListLine(SteelFrameLineKind.Moved, line.Said))));
            yield return new SteelFrameCard("Lo que cambiaría", new[]
            {
                Title(isBoth ? fix.ChangesColumn ? "En cada columna" : "En las columnas" : "En la columna " + Letter(isRight)), Changes(SteelFramePieces.ColumnChange(_parts.SideAt(isRight), after.Parts.SideAt(isRight)), isBoth),
                Title(isBoth ? fix.ChangesBeam ? "En cada punta de la viga" : "En la viga" : "En la viga, punta " + Letter(isRight)), Changes(SteelFramePieces.BeamChange(_parts, after.Parts, isBoth), false),
            });

            if (DestinationBlocks(fix, isRight).ToArray() is { Length: > 0 } where) yield return new SteelFrameCard("Dónde queda el cambio", where);
            yield return new SteelFrameAction(new MezzanineButton("Aplicar la propuesta", "Aplicar la propuesta", Apply, () => CanApply));
            yield return Openers(isRight);
            yield return new MezzanineNote("O ábrelas y arréglalo tú. Nada cambia hasta que aplicas.");
        }

        // ------------------------------------------------------------------ where the change stays

        // The templates of the pieces the proposal changes; only of the ones that follow one.
        private IReadOnlyList<SteelFramePiece> FollowersOf(SteelFrameFix fix, bool isRight)
        {
            var pieces = new List<SteelFramePiece>();
            if (fix.ChangesColumn && Content.SideAt(isRight).ColumnTemplateId != null) pieces.Add(ColumnPieceOf(isRight));
            if (fix.ChangesBeam && Content.BeamTemplateId != null) pieces.Add(SteelFramePiece.Beam);
            return pieces;
        }

        private string TemplateNameOf(SteelFramePiece piece) => piece == SteelFramePiece.Beam ? Content.BeamTemplateName : Content.SideAt(IsRightOf(piece)).ColumnTemplateName;

        // Why the change cannot stay in the templates they follow, or in new ones.
        private string DestinationRefusal(Destination destination, IReadOnlyList<SteelFramePiece> pieces) => destination == Destination.OnlyHere ? null
            : PiecesRefusal ?? (destination == Destination.Templates && pieces.FirstOrDefault(piece => !IsInDrawing(piece), (SteelFramePiece)(-1)) is var gone && (int)gone >= 0 ? "La plantilla «" + TemplateNameOf(gone) + "» no está en el dibujo." : null);

        private Destination DestinationNow(IReadOnlyList<SteelFramePiece> pieces) => pieces.Count == 0 || DestinationRefusal(_destination, pieces) != null ? Destination.OnlyHere : _destination;

        private IEnumerable<MezzanineBlock> DestinationBlocks(SteelFrameFix fix, bool isRight)
        {
            var pieces = FollowersOf(fix, isRight);
            if (pieces.Count == 0) yield break;
            var (names, are) = (string.Join(" y ", pieces.Select(piece => "«" + TemplateNameOf(piece) + "»")), pieces.Count > 1);
            SteelFrameChoice Choice(Destination one, string header, string text) => new SteelFrameChoice("Dónde queda el cambio", header, DestinationRefusal(one, pieces) ?? text, () => DestinationNow(pieces) == one, () =>
            {
                _destination = one;
                Refresh();
            }, isOn: DestinationRefusal(one, pieces) == null);
            var carried = pieces.Any(IsChanged) ? " También lleva lo que ya habías cambiado en este marco." : string.Empty;
            yield return new SteelFrameChoices(new[]
            {
                Choice(Destination.OnlyHere, "Solo en este marco", (are ? "Las plantillas " : "La plantilla ") + names + (are ? " no cambian." : " no cambia.")),
                Choice(Destination.NewTemplates, are ? "En plantillas nuevas" : "En una plantilla nueva", (are ? "Sirven" : "Sirve") + " para otros marcos." + carried),
                Choice(Destination.Templates, (are ? "En las plantillas " : "En la plantilla ") + names, string.Join(" ", pieces.Select(piece => piece == SteelFramePiece.Beam ? UsesText(EntryOfBeam()) : UsesText(EntryOf(Content.SideAt(IsRightOf(piece))))).Distinct())
                    + " Los otros marcos se quedan como están." + carried),
            });
            if (DestinationNow(pieces) != Destination.NewTemplates) yield break;
            yield return new MezzanineFields(pieces.Select(piece => piece == SteelFramePiece.Beam
                ? new SteelFrameNameBox("Nombre de la plantilla nueva de viga", () => NewBeamName, value => _newBeam = value, () => NameProblem(true, NewBeamName)).With("Nombre, la viga", 144)
                : new SteelFrameNameBox("Nombre de la plantilla nueva de columna", () => NewColumnName, value => _newColumn = value, () => NameProblem(false, NewColumnName)).With("Nombre, la columna", 144)).ToArray());
        }

        private string NewColumnName => _newColumn ?? NextPieceName(isBeam: false);

        private string NewBeamName => _newBeam ?? NextPieceName(isBeam: true);

        // ------------------------------------------------------------------ applying it

        private bool CanApply
        {
            get
            {
                if (_check == null || FixNow is not { } fix) return false;
                var pieces = FollowersOf(fix, IsRightShown);
                return DestinationNow(pieces) != Destination.NewTemplates
                    || (!(pieces.Contains(SteelFramePiece.Beam) && NameProblem(true, NewBeamName) != null) && !(pieces.Any(piece => piece != SteelFramePiece.Beam) && NameProblem(false, NewColumnName) != null));
            }
        }

        // The proposal is the frame now. When it stays in templates AutoCAD writes them, and the pieces follow them once it did.
        private void Apply()
        {
            if (!CanApply) return;
            var (fix, isRight, isBoth) = (FixNow, IsRightShown, _check.AreEqual);
            var pieces = FollowersOf(fix, isRight);
            var destination = DestinationNow(pieces);
            SteelColumnTemplate column = null;
            SteelBeamTemplate beam = null;
            if (destination != Destination.OnlyHere)
            {
                if (pieces.Any(piece => piece != SteelFramePiece.Beam))
                {
                    var content = fix.Frame.Content.SideAt(isRight).Column;
                    column = destination == Destination.Templates ? EntryOf(Content.SideAt(isRight)).Template with { Content = content } : new SteelColumnTemplate(Guid.NewGuid().ToString(), NewColumnName.Trim(), content);
                }

                if (pieces.Contains(SteelFramePiece.Beam))
                    beam = destination == Destination.Templates ? EntryOfBeam().Template with { Content = fix.Frame.Content.Beam } : new SteelBeamTemplate(Guid.NewGuid().ToString(), NewBeamName.Trim(), fix.Frame.Content.Beam);
            }

            var changed = new List<string>();
            if (fix.ChangesColumn) changed.Add(isBoth ? "las dos columnas cambiaron" : "la columna " + Letter(isRight) + " cambió");
            if (fix.ChangesBeam) changed.Add(isBoth ? "la viga cambió en sus dos puntas" : "la viga cambió en su punta " + Letter(isRight));
            var saved = new[] { column?.Name, beam?.Name }.Where(name => name != null).Select(name => "«" + name + "»").ToArray();
            var said = "Listo. " + Capital(string.Join(" y ", changed)) + "." + (saved.Length > 0
                ? " Quedó guardado en " + (destination == Destination.NewTemplates ? saved.Length > 1 ? "las plantillas nuevas " : "la plantilla nueva " : saved.Length > 1 ? "las plantillas " : "la plantilla ") + string.Join(" y ", saved) + ". «Deshacer» regresa este marco; la plantilla se regresa con «U» en AutoCAD."
                : pieces.Count > 0 ? " Solo en este marco: " + (pieces.Count > 1 ? "las plantillas no se tocaron." : "la plantilla no se tocó.") : string.Empty);

            Change(_ => fix.Frame);
            if (saved.Length == 0)
            {
                _done = said;
                Refresh();
                return;
            }

            _doneWhenWritten = said;
            if (WritePieces(column, beam) is not { } refusal) return;
            // It was not asked: what the page had stays.
            _doneWhenWritten = null;
            Undo();
            Say(refusal, failed: true);
        }
    }
}

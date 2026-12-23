using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.StructuralSections;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-88 (ADR-0087, D-80): what the pages «Columna» and «Viga» have around them when they are the fields of a piece of a frame. They write nothing and read nothing: the page «Marco
    /// rígido» does.
    /// </summary>
    internal sealed class SteelPieceHost : ISteelColumnPageHost, ISteelBeamPageHost
    {
        private readonly Action<Exception> _showError;

        internal SteelPieceHost(Action<Exception> showError) => _showError = showError;

        public bool HasSteelColumnDoor => false;

        public bool HasSteelBeamDoor => false;

        public bool HasDrawing => false;

        public bool OtherRequestWaiting => false;

        public bool IsPresented(SessionId session) => false;

        public string RequestSteelColumnWrite(SteelColumnWriteRequest request, SteelColumnOperation operation) => SteelColumnPageViewModel.NoDoorText;

        public string RequestSteelColumnTemplates() => SteelColumnPageViewModel.NoDoorText;

        public string RequestSteelColumn(string rackId) => SteelColumnPageViewModel.NoDoorText;

        public void SaveSteelColumnToLibrary()
        {
        }

        public string RequestSteelBeamWrite(SteelBeamWriteRequest request, SteelBeamOperation operation) => SteelBeamPageViewModel.NoDoorText;

        public string RequestSteelBeamTemplates() => SteelBeamPageViewModel.NoDoorText;

        public string RequestSteelBeam(string rackId) => SteelBeamPageViewModel.NoDoorText;

        public void SaveSteelBeamToLibrary()
        {
        }

        public void GoHome()
        {
        }

        public void ShowError(Exception exception) => _showError(exception);
    }

    /// <summary>
    /// The page «Columna» as the fields of a column of a frame: the same tabs, the same parts and the same pictures, without what is of a loose one: its name, its height, its views, its
    /// template and its BOM. Every change goes to the frame, which gives the column back as it has it, so «Deshacer» is of the frame.
    /// </summary>
    public sealed partial class SteelColumnPageViewModel
    {
        private readonly Action<SteelColumnContent> _owner; // null: the page on its own
        private int? _ofFrame; // which of its beams is the one of the frame
        private string _frameBeam; // the section of the beam of the frame
        private bool _isTelling;

        internal static SteelColumnPageViewModel ForFrame(Func<StructuralSectionCatalog> loadCatalog, Action<Exception> showError, Action<SteelColumnContent> changed) =>
            new SteelColumnPageViewModel(new SteelPieceHost(showError), loadCatalog, changed);

        public bool IsPiece => _owner != null;

        /// <summary>A box of the tab has something that could not be read.</summary>
        internal bool HasUnread => AllCells.OfType<SteelBeamMeasure>().Any(box => box.Unread != null);

        /// <summary>The beam of the tab «Vigas que recibe» is the one of the frame.</summary>
        private bool IsOfFrame => IsPiece && _arrival == _ofFrame;

        private void Tell(SteelColumnContent content)
        {
            if (Equals(content, _column.Content)) return;
            _isTelling = true;
            try
            {
                _owner(content);
            }
            finally
            {
                _isTelling = false;
            }
        }

        // The column may have been made for another beam than the one the frame has.
        private string OfFrameText(SteelColumnArrival arrival) => arrival.Beam.SectionId == _frameBeam ? "Es la viga del marco. "
            : "Aquí llega la viga del marco, que es " + NamedSection(_frameBeam) + "; la columna se hizo para una " + NamedSection(arrival.Beam.SectionId) + ". ";

        private string NamedSection(string sectionId) => sectionId != null && _catalog != null && _catalog.TryGetById(sectionId, out var section) ? section.DisplayName : sectionId ?? string.Empty;

        /// <summary>The beam templates of the drawing, for the beams its other sides take, and the section of the beam of the frame.</summary>
        internal void TakeFrameBeams(IReadOnlyList<SteelBeamTemplate> beams, string frameBeam)
        {
            _frameBeam = frameBeam;
            if (!ReferenceEquals(beams, _beams)) TakeBeams(beams);
        }

        /// <summary>The column as the frame has it now; <paramref name="isOther"/>, another one than the page had.</summary>
        internal void ShowPiece(SteelColumn column, int? ofFrame, bool isOther)
        {
            ReadCatalog();
            if (!HasColumn) return;
            var isMoved = ofFrame != _ofFrame;
            _ofFrame = ofFrame;
            if (isOther)
            {
                Load(column);
                return;
            }

            if (Equals(column, _column) && !isMoved) return;
            if (!_isTelling && !Equals(column.Content, _column.Content))
            {
                Forget(butGroutFor: SectionNow); // what was remembered was of what is undone, or of what the frame changed
                _customSizes.Clear();
            }

            Show(column);
        }
    }

    /// <summary>The page «Viga» as the fields of the beam of a frame, in the same way; its length is of the frame.</summary>
    public sealed partial class SteelBeamPageViewModel
    {
        private readonly Action<SteelBeamContent> _owner;
        private bool _isTelling;

        internal static SteelBeamPageViewModel ForFrame(Func<StructuralSectionCatalog> loadCatalog, Action<Exception> showError, Action<SteelBeamContent> changed) =>
            new SteelBeamPageViewModel(new SteelPieceHost(showError), loadCatalog, changed);

        public bool IsPiece => _owner != null;

        internal bool HasUnread => AllCells.OfType<SteelBeamMeasure>().Any(box => box.Unread != null);

        private void Tell(SteelBeamContent content)
        {
            if (Equals(content, _beam.Content)) return;
            _isTelling = true;
            try
            {
                _owner(content);
            }
            finally
            {
                _isTelling = false;
            }
        }

        internal void ShowPiece(SteelBeam beam, bool isOther)
        {
            ReadCatalog();
            if (!HasBeam) return;
            if (isOther)
            {
                Load(beam);
                return;
            }

            if (Equals(beam, _beam)) return;
            // Both ends are changed together again when they are the same, as when a beam opens.
            if (!_isTelling && !Equals(beam.Content, _beam.Content)) _endsTogether = Equals(beam.Content.Left, beam.Content.Right);
            Show(beam);
        }
    }
}

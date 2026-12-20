using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>What kind of element of a rack a linked measure belongs to (I-74 Lote 04, ADR-0056).</summary>
    public enum SelectivePlaceKind
    {
        /// <summary>A line in depth.</summary>
        Fondo = 1,

        /// <summary>The gap between a fondo and the next one.</summary>
        Separator,

        /// <summary>A front of a fondo.</summary>
        Front,

        /// <summary>A cell: a level of a front of a fondo.</summary>
        Cell,

        /// <summary>A post of the rack, the same one in every fondo.</summary>
        Post,

        /// <summary>
        /// I-74 Lote 09 (ADR-0062): a box of the grid of the tope and the parrilla, a front and a level counted as the family keeps them
        /// (the larguero from below), the same one in every fondo.
        /// </summary>
        SafetyCell,

        /// <summary>I-74 Lote 10: a tramo of the «medio frente» of a front of a fondo, counted from the left.</summary>
        Segment,

        /// <summary>
        /// I-74 Lote 11: the front post of a post line, the one of the fondo 1, where the railing of a mezzanine rises (I-75). It is there only
        /// in a rack of formed cabeceras and where the fondo 1 reaches.
        /// </summary>
        FrontPost,

        /// <summary>I-74 Lote 11: the back post of a post line, the one of the last fondo; the same rules as <see cref="FrontPost"/>.</summary>
        BackPost,

        // I-74 Lote 15 (ADR-0064): a Dinámico has no fondos as elements; its position is its front and, for a cell, its level.

        /// <summary>A front of a Dinámico.</summary>
        DynamicFront,

        /// <summary>A cell of a Dinámico: a level of a front.</summary>
        DynamicCell,

        /// <summary>I-74 Lote 16: a level of the grid of the desviador at a post of the rack (decision 9 of the Owner).</summary>
        PostLevel,

        // I-74 Lote 17 (ADR-0064, Q-2): in a Push Back each side has its own link, so the side goes first (1 is A and 2 is B). What is of the
        // rack and not of a side (the beds of a cell, the desviador) keeps the places of above.

        /// <summary>A side of a Push Back.</summary>
        Side,

        /// <summary>A front of a side of a Push Back.</summary>
        SideFront,

        /// <summary>A cell of a side of a Push Back: a level of a front.</summary>
        SideCell,

        /// <summary>A post of the rack, seen from a side of a Push Back: its botas and its defense there.</summary>
        SidePost,

        /// <summary>I-74 Lote 20: the arm of a Cantilever at a station, a level and a side (0 is +Y and 1 is −Y), as its matrix names it.</summary>
        ArmCell,

        /// <summary>I-74 Lote 21 (ADR-0066): a level of a frente or level template of the drawing, from below. It is of no rack.</summary>
        TemplateLevel,

        // I-79 Lote 8 (ADR-0079): a picking tower has its fronts as a Dinámico; its levels are of the whole tower, and a cell has its two sides.

        /// <summary>A level of a picking tower over the floor, from below.</summary>
        TowerLevel,

        /// <summary>What a side of a cell of a picking tower carries: a front, a level (0 is the floor) and a side (0 is A and 1 is B).</summary>
        TowerCell,

        /// <summary>A front and a level of a picking tower, for its two sides: the bed that crosses it, and the entrance guide (Lote 10).</summary>
        TowerBed,

        /// <summary>I-79 Lote 10: a level of a line of posts of a picking tower, where its deflector goes (0 is the floor).</summary>
        TowerPostLevel,

        /// <summary>
        /// I-79 Lote 11: a header of a line of posts of a picking tower: the line, where it is counted from (0 is the face of side A, 1 the one of side B
        /// and 2, over the central tunnel, its side A) and its number there.
        /// </summary>
        TowerHeader,
    }

    /// <summary>
    /// One element of a rack, by its position (zero-based), and its place in a <see cref="PropertyId"/>: <c>base@2</c>, <c>base@1.3</c>,
    /// <c>base@1.3.2</c>, one-based, as the window numbers it (I-74 Lote 04, ADR-0056). The position is an identity because a rack only grows
    /// and shrinks at its tail: nothing is inserted or reordered before an element that stays.
    /// </summary>
    public readonly record struct SelectivePlace(SelectivePlaceKind Kind, int A, int B = 0, int C = 0)
    {
        /// <summary>By fondo, then by front, then by level, as the window lists them.</summary>
        public static readonly IComparer<SelectivePlace> ByPosition = Comparer<SelectivePlace>.Create(
            (a, b) => a.A != b.A ? a.A.CompareTo(b.A) : a.B != b.B ? a.B.CompareTo(b.B) : a.C.CompareTo(b.C));

        private const char Mark = '@';
        private const int Last = 9999;

        public static SelectivePlace Fondo(int fondo) => new SelectivePlace(SelectivePlaceKind.Fondo, fondo);

        public static SelectivePlace Separator(int gap) => new SelectivePlace(SelectivePlaceKind.Separator, gap);

        public static SelectivePlace Front(int fondo, int front) => new SelectivePlace(SelectivePlaceKind.Front, fondo, front);

        public static SelectivePlace Cell(int fondo, int front, int level) => new SelectivePlace(SelectivePlaceKind.Cell, fondo, front, level);

        public static SelectivePlace Post(int post) => new SelectivePlace(SelectivePlaceKind.Post, post);

        /// <summary>The box of the grid of the safety at a front and a larguero (ADR-0062), as the family keeps its marks.</summary>
        public static SelectivePlace SafetyCell(int front, int larguero) => new SelectivePlace(SelectivePlaceKind.SafetyCell, front, larguero);

        /// <summary>The tramo <paramref name="tramo"/> of the front <paramref name="front"/> of the fondo <paramref name="fondo"/> (I-74 Lote 10).</summary>
        public static SelectivePlace Segment(int fondo, int front, int tramo) => new SelectivePlace(SelectivePlaceKind.Segment, fondo, front, tramo);

        /// <summary>The front post (fondo 1) of the post line <paramref name="post"/>, where its railing rises (I-74 Lote 11).</summary>
        public static SelectivePlace FrontPost(int post) => new SelectivePlace(SelectivePlaceKind.FrontPost, post);

        /// <summary>The back post (last fondo) of the post line <paramref name="post"/>, where its railing rises (I-74 Lote 11).</summary>
        public static SelectivePlace BackPost(int post) => new SelectivePlace(SelectivePlaceKind.BackPost, post);

        /// <summary>The front <paramref name="front"/> of a Dinámico (I-74 Lote 15).</summary>
        public static SelectivePlace DynamicFront(int front) => new SelectivePlace(SelectivePlaceKind.DynamicFront, front);

        /// <summary>The level <paramref name="level"/> of the front <paramref name="front"/> of a Dinámico (I-74 Lote 15).</summary>
        public static SelectivePlace DynamicCell(int front, int level) => new SelectivePlace(SelectivePlaceKind.DynamicCell, front, level);

        /// <summary>The level <paramref name="level"/> of the desviador at the post <paramref name="post"/> (I-74 Lote 16).</summary>
        public static SelectivePlace PostLevel(int post, int level) => new SelectivePlace(SelectivePlaceKind.PostLevel, post, level);

        /// <summary>A side of a Push Back (I-74 Lote 17): 0 is A and 1 is B.</summary>
        public static SelectivePlace Side(int side) => new SelectivePlace(SelectivePlaceKind.Side, side);

        /// <summary>The front <paramref name="front"/> of a side of a Push Back (I-74 Lote 17).</summary>
        public static SelectivePlace SideFront(int side, int front) => new SelectivePlace(SelectivePlaceKind.SideFront, side, front);

        /// <summary>The level <paramref name="level"/> of the front <paramref name="front"/> of a side of a Push Back (I-74 Lote 17).</summary>
        public static SelectivePlace SideCell(int side, int front, int level) => new SelectivePlace(SelectivePlaceKind.SideCell, side, front, level);

        /// <summary>The post <paramref name="post"/> of the rack in a side of a Push Back (I-74 Lote 17).</summary>
        public static SelectivePlace SidePost(int side, int post) => new SelectivePlace(SelectivePlaceKind.SidePost, side, post);

        /// <summary>The arm of a Cantilever in that cell of its matrix (I-74 Lote 20).</summary>
        public static SelectivePlace ArmCell(int station, int level, int side) => new SelectivePlace(SelectivePlaceKind.ArmCell, station, level, side);

        /// <summary>The level <paramref name="level"/> of a frente or level template of the drawing (I-74 Lote 21).</summary>
        public static SelectivePlace TemplateLevel(int level) => new SelectivePlace(SelectivePlaceKind.TemplateLevel, level);

        /// <summary>The level <paramref name="level"/> of a picking tower, 1 for the first one over the floor (I-79 Lote 8).</summary>
        public static SelectivePlace TowerLevel(int level) => new SelectivePlace(SelectivePlaceKind.TowerLevel, level - 1);

        /// <summary>A side of a cell of a picking tower: its front, 1 for the first one; its level, 0 for the floor; and its side, 0 for A (I-79 Lote 8).</summary>
        public static SelectivePlace TowerCell(int front, int level, int side) => new SelectivePlace(SelectivePlaceKind.TowerCell, front - 1, level, side);

        /// <summary>The bed that crosses a picking tower in a front and a level, numbered as <see cref="TowerCell"/> (I-79 Lote 8).</summary>
        public static SelectivePlace TowerBed(int front, int level) => new SelectivePlace(SelectivePlaceKind.TowerBed, front - 1, level);

        /// <summary>A level of a line of posts of a picking tower: the line, 0 for the first one, and the level, 0 for the floor (I-79 Lote 10).</summary>
        public static SelectivePlace TowerPostLevel(int line, int level) => new SelectivePlace(SelectivePlaceKind.TowerPostLevel, line, level);

        /// <summary>A header of a line of posts of a picking tower, 0 for the first line and for the first header (I-79 Lote 11).</summary>
        public static SelectivePlace TowerHeader(int line, int zone, int header) => new SelectivePlace(SelectivePlaceKind.TowerHeader, line, zone, header);

        /// <summary>True for the places that start with a side.</summary>
        internal static bool IsSided(SelectivePlaceKind kind)
            => kind is SelectivePlaceKind.Side or SelectivePlaceKind.SideFront or SelectivePlaceKind.SideCell or SelectivePlaceKind.SidePost;

        /// <summary>The identity of the measure <paramref name="baseProperty"/> in this place.</summary>
        public PropertyId Of(PropertyId baseProperty)
            => PropertyId.Parse(baseProperty.Value + Mark + string.Join(".", Coordinates().Select(index => (index + 1).ToString(CultureInfo.InvariantCulture))));

        /// <summary>The measure of <paramref name="property"/> with no place; itself when it has none.</summary>
        public static PropertyId BaseOf(PropertyId property)
        {
            var at = property.Value.IndexOf(Mark);
            return at <= 0 ? property : PropertyId.Parse(property.Value.Substring(0, at));
        }

        /// <summary>
        /// Reads the place of <paramref name="property"/>, of the kind its measure has. Only the canonical form is a place: the exact number
        /// of coordinates, whole numbers from 1 with no sign, space or leading zero. Anything else is a property this version does not know.
        /// </summary>
        internal static bool TryRead(PropertyId property, SelectivePlaceKind kind, out SelectivePlace place)
        {
            place = default;
            var at = property.Value.IndexOf(Mark);
            if (at <= 0) return false;
            var parts = property.Value.Substring(at + 1).Split('.');
            if (parts.Length != CountOf(kind)) return false;
            var read = new int[3];
            for (var i = 0; i < parts.Length; i++)
            {
                if (!int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out var number) || number < 1 || number > Last
                    || number.ToString(CultureInfo.InvariantCulture) != parts[i]) return false;
                read[i] = number - 1;
            }

            if (IsSided(kind) && read[0] > 1) return false; // a rack has two sides
            if (kind is SelectivePlaceKind.ArmCell or SelectivePlaceKind.TowerCell && read[2] > 1) return false; // and so has a column, and a tower
            if (kind == SelectivePlaceKind.TowerHeader && read[1] > 2) return false; // two faces and the tunnel

            place = new SelectivePlace(kind, read[0], read[1], read[2]);
            return true;
        }

        /// <summary>«F3 · N2 del fondo 1», «F3 del fondo 1», «el fondo 2», «los fondos 1 y 2», «P4», «F3 · larguero 2», «F3 · tramo 2 del fondo 1».</summary>
        public string Name => Kind switch
        {
            SelectivePlaceKind.Cell => "F" + N(B) + " · N" + N(C) + " del fondo " + N(A),
            SelectivePlaceKind.Segment => "F" + N(B) + " · tramo " + N(C) + " del fondo " + N(A),
            SelectivePlaceKind.SafetyCell => "F" + N(A) + " · larguero " + N(B),
            SelectivePlaceKind.Front => "F" + N(B) + " del fondo " + N(A),
            SelectivePlaceKind.Separator => "los fondos " + N(A) + " y " + N(A + 1),
            SelectivePlaceKind.DynamicFront => "F" + N(A),
            SelectivePlaceKind.DynamicCell => "F" + N(A) + " · N" + N(B),
            SelectivePlaceKind.Post or SelectivePlaceKind.FrontPost or SelectivePlaceKind.BackPost => "P" + N(A),
            SelectivePlaceKind.PostLevel => "P" + N(A) + " · N" + N(B),
            SelectivePlaceKind.Side => A == 0 ? "el lado A" : "el lado B",
            SelectivePlaceKind.SideFront => "F" + N(B) + OfSide,
            SelectivePlaceKind.SideCell => "F" + N(B) + " · N" + N(C) + OfSide,
            SelectivePlaceKind.SidePost => "P" + N(B) + OfSide,
            SelectivePlaceKind.ArmCell => "E" + N(A) + " · N" + N(B) + (C == 0 ? " +Y" : " −Y"),
            SelectivePlaceKind.TemplateLevel => "N" + N(A),
            SelectivePlaceKind.TowerLevel => "el nivel " + N(A),
            SelectivePlaceKind.TowerCell => "F" + N(A) + " · " + TowerRow + (C == 0 ? " del lado A" : " del lado B"),
            SelectivePlaceKind.TowerBed => "F" + N(A) + " · " + TowerRow,
            SelectivePlaceKind.TowerPostLevel => "P" + N(A) + " · " + TowerRow,
            SelectivePlaceKind.TowerHeader => "P" + N(A) + " · cabecera " + N(C) + (B == 0 ? " desde el lado A" : B == 1 ? " desde el lado B" : " sobre el túnel"),
            _ => "el fondo " + N(A),
        };

        // The floor of a tower is its level 0.
        private string TowerRow => B == 0 ? "piso" : "N" + B.ToString(CultureInfo.InvariantCulture);

        // Side A says nothing: it is the one a rack of one way has.
        private string OfSide => A == 0 ? string.Empty : " del lado B";

        /// <summary>The name after the one of its measure: «… de F3 · N2 del fondo 1», «… del fondo 2», «… entre los fondos 1 y 2».</summary>
        internal string After => Kind switch
        {
            SelectivePlaceKind.Separator => " entre " + Name,
            SelectivePlaceKind.Fondo or SelectivePlaceKind.TowerLevel => " d" + Name,
            SelectivePlaceKind.Side => OfSide,
            _ => " de " + Name,
        };

        /// <summary>What a rack without this element says: «el rack no tiene F3 · N2 del fondo 1».</summary>
        internal string Missing => Kind switch
        {
            SelectivePlaceKind.Separator => "el rack no tiene separación entre " + Name,
            SelectivePlaceKind.FrontPost => "en " + Name + " no hay poste de adelante que suba (solo en cabecera formada, donde llega el fondo 1)",
            SelectivePlaceKind.BackPost => "en " + Name + " no hay poste de atrás que suba (solo en cabecera formada, donde llega el último fondo)",
            SelectivePlaceKind.Side => A == 0 ? "el rack no tiene lado A" : "el rack no tiene lado B",
            SelectivePlaceKind.TemplateLevel => "la plantilla no tiene " + Name,
            _ => "el rack no tiene " + Name,
        };

        /// <summary>«24 celdas», «2 fondos»: how many elements of a kind a text counts instead of naming them.</summary>
        internal static string CountText(SelectivePlaceKind kind, int count) => N(count - 1) + " " + (kind switch
        {
            SelectivePlaceKind.Cell or SelectivePlaceKind.DynamicCell or SelectivePlaceKind.SideCell or SelectivePlaceKind.TowerCell or SelectivePlaceKind.TowerBed
                => count == 1 ? "celda" : "celdas",
            SelectivePlaceKind.Front or SelectivePlaceKind.DynamicFront or SelectivePlaceKind.SideFront => count == 1 ? "frente" : "frentes",
            SelectivePlaceKind.Side => count == 1 ? "lado" : "lados",
            SelectivePlaceKind.Separator => count == 1 ? "separación" : "separaciones",
            SelectivePlaceKind.Post or SelectivePlaceKind.FrontPost or SelectivePlaceKind.BackPost or SelectivePlaceKind.SidePost => count == 1 ? "poste" : "postes",
            SelectivePlaceKind.SafetyCell => count == 1 ? "casilla" : "casillas",
            SelectivePlaceKind.Segment => count == 1 ? "tramo" : "tramos",
            SelectivePlaceKind.PostLevel or SelectivePlaceKind.TowerPostLevel => count == 1 ? "nivel de un poste" : "niveles de los postes",
            SelectivePlaceKind.TowerHeader => count == 1 ? "cabecera" : "cabeceras",
            SelectivePlaceKind.ArmCell => count == 1 ? "brazo" : "brazos",
            SelectivePlaceKind.TemplateLevel or SelectivePlaceKind.TowerLevel => count == 1 ? "nivel" : "niveles",
            _ => count == 1 ? "fondo" : "fondos",
        });

        private IEnumerable<int> Coordinates() => new[] { A, B, C }.Take(CountOf(Kind));

        private static int CountOf(SelectivePlaceKind kind)
            => kind switch
            {
                SelectivePlaceKind.Cell or SelectivePlaceKind.Segment or SelectivePlaceKind.SideCell or SelectivePlaceKind.ArmCell
                    or SelectivePlaceKind.TowerCell or SelectivePlaceKind.TowerHeader => 3,
                SelectivePlaceKind.Front or SelectivePlaceKind.SafetyCell or SelectivePlaceKind.DynamicCell or SelectivePlaceKind.PostLevel
                    or SelectivePlaceKind.SideFront or SelectivePlaceKind.SidePost or SelectivePlaceKind.TowerBed or SelectivePlaceKind.TowerPostLevel => 2,
                _ => 1,
            };

        private static string N(int index) => (index + 1).ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Finds the element of a place in a document or in a design, and nothing else (I-74 Lote 04, ADR-0056): the rows of the catalogue move one
    /// field of what this hands them. A fondo with no matrix of its own (a document of before the fondos had one) has no fronts or cells here.
    /// </summary>
    internal static class SelectivePlaces
    {
        internal static bool Exists(SelectivePalletDesignDocument document, SelectivePlace place)
            => place.Kind switch
            {
                SelectivePlaceKind.Fondo => place.A < FondosOf(document.DepthCount ?? 1),
                SelectivePlaceKind.Separator => place.A < FondosOf(document.DepthCount ?? 1) - 1,
                SelectivePlaceKind.Front => Bay(document, place) != null,
                SelectivePlaceKind.Cell => Cell(document, place) != null,
                SelectivePlaceKind.Segment => Segment(document, place) != null,
                SelectivePlaceKind.SafetyCell => place.B < GridLevels(Enumerable.Range(0, FondosOf(document.DepthCount ?? 1))
                    .Select(fondo => Bays(document, fondo) is { } bays && place.A < bays.Count && bays[place.A] is { } bay
                        ? Largueros(bay.Levels?.Count ?? 0, bay.FloorBeam) : 0)),
                SelectivePlaceKind.FrontPost => Railing(document.HeaderConstruction ?? FrameConstruction.Formed) && place.A <= FrontCount(document, 0),
                SelectivePlaceKind.BackPost => Railing(document.HeaderConstruction ?? FrameConstruction.Formed)
                                               && place.A <= FrontCount(document, FondosOf(document.DepthCount ?? 1) - 1),
                SelectivePlaceKind.PostLevel => place.A < PostsOf(Enumerable.Range(0, FondosOf(document.DepthCount ?? 1)).Select(fondo => Bays(document, fondo)?.Count ?? 0))
                    && place.B < DeflectorLevels(Enumerable.Range(0, FondosOf(document.DepthCount ?? 1)).SelectMany(fondo => Beside(place.A)
                        .Select(front => Bays(document, fondo) is { } bays && front < bays.Count ? bays[front]?.Levels?.Count ?? 0 : 0))),
                _ => place.A < PostsOf(Enumerable.Range(0, FondosOf(document.DepthCount ?? 1)).Select(fondo => Bays(document, fondo)?.Count ?? 0)),
            };

        internal static bool Exists(SelectivePalletDesign design, SelectivePlace place)
            => place.Kind switch
            {
                SelectivePlaceKind.Fondo => place.A < FondosOf(design.DepthCount),
                SelectivePlaceKind.Separator => place.A < FondosOf(design.DepthCount) - 1,
                SelectivePlaceKind.Front => Bay(design, place) != null,
                SelectivePlaceKind.Cell => Cell(design, place) != null,
                SelectivePlaceKind.Segment => Segment(design, place) != null,
                SelectivePlaceKind.SafetyCell => place.B < GridLevels(design, place.A),
                SelectivePlaceKind.FrontPost => Railing(design.HeaderConstruction) && place.A <= FrontCount(design, 0),
                SelectivePlaceKind.BackPost => Railing(design.HeaderConstruction) && place.A <= FrontCount(design, FondosOf(design.DepthCount) - 1),
                SelectivePlaceKind.PostLevel => place.A < PostsOf(Enumerable.Range(0, FondosOf(design.DepthCount)).Select(fondo => Bays(design, fondo)?.Count ?? 0))
                    && place.B < DeflectorLevels(design, place.A),
                _ => place.A < PostsOf(Enumerable.Range(0, FondosOf(design.DepthCount)).Select(fondo => Bays(design, fondo)?.Count ?? 0)),
            };

        // Whether the posts of a rack of that construction rise as a railing (I-75): only formed cabeceras.
        private static bool Railing(FrameConstruction construction) => HeaderConstructionRules.For(construction).HasRailingPosts;

        /// <summary>Every element of <paramref name="kind"/> the design has, in its order.</summary>
        internal static IEnumerable<SelectivePlace> All(SelectivePalletDesign design, SelectivePlaceKind kind)
        {
            var fondos = FondosOf(design.DepthCount);
            switch (kind)
            {
                case SelectivePlaceKind.Fondo:
                    return Enumerable.Range(0, fondos).Select(SelectivePlace.Fondo);
                case SelectivePlaceKind.Separator:
                    return Enumerable.Range(0, fondos - 1).Select(SelectivePlace.Separator);
                case SelectivePlaceKind.Post:
                    return Enumerable.Range(0, PostsOf(Enumerable.Range(0, fondos).Select(fondo => Bays(design, fondo)?.Count ?? 0))).Select(SelectivePlace.Post);
                case SelectivePlaceKind.FrontPost:
                    return Railing(design.HeaderConstruction) ? Enumerable.Range(0, FrontCount(design, 0) + 1).Select(SelectivePlace.FrontPost) : Enumerable.Empty<SelectivePlace>();
                case SelectivePlaceKind.BackPost:
                    return Railing(design.HeaderConstruction)
                        ? Enumerable.Range(0, FrontCount(design, fondos - 1) + 1).Select(SelectivePlace.BackPost)
                        : Enumerable.Empty<SelectivePlace>();
                case SelectivePlaceKind.PostLevel:
                    return All(design, SelectivePlaceKind.Post)
                        .SelectMany(post => Enumerable.Range(0, DeflectorLevels(design, post.A)).Select(level => SelectivePlace.PostLevel(post.A, level)));
                case SelectivePlaceKind.SafetyCell:
                    return Enumerable.Range(0, Enumerable.Range(0, fondos).Max(fondo => Bays(design, fondo)?.Count ?? 0))
                        .SelectMany(front => Enumerable.Range(0, GridLevels(design, front)).Select(level => SelectivePlace.SafetyCell(front, level)));
                default:
                    var fronts = Enumerable.Range(0, fondos)
                        .SelectMany(fondo => Enumerable.Range(0, Bays(design, fondo)?.Count ?? 0).Select(front => SelectivePlace.Front(fondo, front)));
                    return kind == SelectivePlaceKind.Front ? fronts
                        : kind == SelectivePlaceKind.Segment
                            ? fronts.SelectMany(at => Enumerable.Range(0, Tramos(Bay(design, at))).Select(tramo => SelectivePlace.Segment(at.A, at.B, tramo)))
                        : fronts.SelectMany(at => Enumerable.Range(0, Bay(design, at)?.Levels.Count ?? 0).Select(level => SelectivePlace.Cell(at.A, at.B, level)));
            }
        }

        internal static SelectiveBayDocument Bay(SelectivePalletDesignDocument document, SelectivePlace place)
            => Bays(document, place.A) is { } bays && place.B < bays.Count ? bays[place.B] : null;

        internal static SelectiveBayDesign Bay(SelectivePalletDesign design, SelectivePlace place)
            => Bays(design, place.A) is { } bays && place.B < bays.Count ? bays[place.B] : null;

        internal static SelectiveCellDocument Cell(SelectivePalletDesignDocument document, SelectivePlace place)
            => Bay(document, place)?.Levels is { } levels && place.C < levels.Count ? levels[place.C] : null;

        internal static SelectiveCell Cell(SelectivePalletDesign design, SelectivePlace place)
            => Bay(design, place)?.Levels is { } levels && place.C < levels.Count ? levels[place.C] : null;

        /// <summary>
        /// I-74 Lote 10: the tramo of a place, while its front is split (two tramos or more: fewer is a whole front, with no tramo). A document
        /// that keeps only the length of before the tramos (<c>MedioFrenteLength</c>) has none here: its tramos are written when it is saved.
        /// </summary>
        internal static SelectiveSegmentDocument Segment(SelectivePalletDesignDocument document, SelectivePlace place)
            => Bay(document, place)?.Segments is { Count: >= 2 } segments && place.C < segments.Count ? segments[place.C] : null;

        internal static SelectiveSegment Segment(SelectivePalletDesign design, SelectivePlace place)
            => Tramos(Bay(design, place)) > place.C ? Bay(design, place).Segments[place.C] : null;

        /// <summary>The calculated tramo of the tramos of a document, read as the resolver reads them on the design.</summary>
        internal static int Calculated(IList<SelectiveSegmentDocument> segments)
            => SelectiveMedioFrente.CalculatedIndex(segments.Select(segment => segment == null ? null : new SelectiveSegment { Length = segment.Length, Loaded = segment.Loaded }));

        /// <summary>The tramos of a front: none when it is whole.</summary>
        internal static int Tramos(SelectiveBayDesign bay) => bay?.Segments is { Count: >= 2 } segments ? segments.Count : 0;

        /// <summary>
        /// How many fronts the fondo <paramref name="fondo"/> has (I-74 Lote 08, ADR-0060): a fondo with no matrix of its own in a document of
        /// before has the ones of the first, as the design read from it.
        /// </summary>
        internal static int FrontCount(SelectivePalletDesignDocument document, int fondo)
            => Bays(document, fondo)?.Count ?? document.Bays?.Count ?? 0;

        internal static int FrontCount(SelectivePalletDesign design, int fondo) => Bays(design, fondo)?.Count ?? design.Bays.Count;

        /// <summary>The number at <paramref name="index"/>; null when the list does not reach it.</summary>
        internal static double? At(IList<double> values, int index) => values != null && index < values.Count ? values[index] : null;

        /// <summary>Puts a number in a list that may be shorter: what is missing before it keeps the meaning it had (<paramref name="missing"/>).</summary>
        internal static void Put(IList<double> values, int index, double value, Func<int, double> missing)
        {
            for (var i = values.Count; i <= index; i++) values.Add(missing(i));
            values[index] = value;
        }

        internal static double Zero(int index) => 0.0;

        /// <summary>The depth of the pallet of a fondo: its own one, else the one of the first fondo, else the one of a document with none.</summary>
        internal static double Depth(double first, IList<double> others, int fondo)
            => fondo > 0 && At(others, fondo - 1) is > 0.0 and var own ? own : first > 0.0 ? first : SelectiveRackDefaults.DefaultPalletDepth;

        private static IList<SelectiveBayDocument> Bays(SelectivePalletDesignDocument document, int fondo)
            => fondo == 0 ? document.Bays
                : fondo < FondosOf(document.DepthCount ?? 1) && fondo <= (document.ExtraFondoBays?.Count ?? 0) ? document.ExtraFondoBays[fondo - 1] : null;

        private static IList<SelectiveBayDesign> Bays(SelectivePalletDesign design, int fondo)
            => fondo == 0 ? design.Bays
                : fondo < FondosOf(design.DepthCount) && fondo <= design.ExtraFondoBays.Count ? design.ExtraFondoBays[fondo - 1] : null;

        private static int FondosOf(int depthCount) => Math.Max(1, depthCount);

        // I-74 Lote 09 (ADR-0062 §1): the levels of the grid of the safety at a front, the most largueros its fondos have (the classic grid,
        // SelectiveSafetyGrid.LevelCounts, read on the design). A box lasts while a fondo has that front with that larguero: fewer fronts,
        // fewer levels or no «larguero a piso» take it away (§5).
        private static int GridLevels(SelectivePalletDesign design, int front)
            => GridLevels(Enumerable.Range(0, FondosOf(design.DepthCount))
                .Select(fondo => Bays(design, fondo) is { } bays && front < bays.Count && bays[front] is { } bay ? Largueros(bay.Levels.Count, bay.FloorBeam) : 0));

        private static int GridLevels(IEnumerable<int> largueros) => largueros.DefaultIfEmpty(0).Max();

        // The largueros of a front, as the resolver puts them: one per level with «larguero a piso»; without it the first pallet rests on the
        // floor, with no larguero under it.
        internal static int Largueros(int levels, bool floorBeam) => levels <= 0 ? 0 : floorBeam ? levels : levels - 1;

        private static int PostsOf(IEnumerable<int> fronts) => fronts.Max() + 1;

        // I-74 Lote 18: the most levels a desviador can have at a post: its first one, and one under each larguero above it of the fronts beside
        // it in every fondo. The rack has fewer when two largueros are at the same height (SelectiveDesviadorPlan counts them); a mark above
        // what it has draws nothing.
        private static int DeflectorLevels(SelectivePalletDesign design, int post)
            => DeflectorLevels(Enumerable.Range(0, FondosOf(design.DepthCount)).SelectMany(fondo => Beside(post)
                .Select(front => Bays(design, fondo) is { } bays && front < bays.Count ? bays[front]?.Levels.Count ?? 0 : 0)));

        private static int DeflectorLevels(IEnumerable<int> levels) => 1 + levels.Sum(count => Math.Max(0, count - 1));

        private static IEnumerable<int> Beside(int post) => post > 0 ? new[] { post - 1, post } : new[] { post };
    }
}

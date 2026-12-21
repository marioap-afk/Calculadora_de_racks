using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using RackCad.Application.Catalogs;
using RackCad.Domain.Systems.Mezzanine;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Mezzanine
{
    /// <summary>
    /// I-78 (Lote 5, ADR-0077): every change the page makes to a mezzanine, as functions from one mezzanine to another. They keep its parts in step (the
    /// cells of every line and aisle, the floors of every type), so a change never leaves one that cannot be read; whether it can be drawn is said by
    /// <see cref="MezzanineRules.ErrorsOf"/>. Lines, cells, floors and aisles are counted from 0.
    /// </summary>
    public static class MezzanineEditing
    {
        /// <summary>How many colours the types of front take in turn.</summary>
        public const int Colors = 8;

        /// <summary>The longest name of a line, in letters.</summary>
        public const int MaxLineName = 12;

        // ------------------------------------------------------------------ the size

        /// <summary>
        /// Another number of cells; the new ones repeat the last one, in the lines, in the aisles and in its largueros chosen by hand. A wall or another mezzanine at a face of
        /// the last one goes on along them; a door, an elevator or an entrance is of its front alone. The last post of the mezzanine goes on being the last one where it has
        /// another cabecera.
        /// </summary>
        public static MezzanineRack WithCells(MezzanineRack rack, int cells)
        {
            cells = Math.Clamp(cells, 1, MezzanineRules.MaxCells);
            var old = rack.CellCount;
            IReadOnlyList<int> Posts(IReadOnlyList<int> posts) =>
                posts.Select(post => post == old + 1 ? cells + 1 : post).Where(post => post <= cells + 1).Distinct().OrderBy(post => post).ToArray();
            IReadOnlyList<T> Resized<T>(IReadOnlyList<T> list) => Enumerable.Range(0, cells).Select(cell => list[Math.Min(cell, list.Count - 1)]).ToArray();
            var added = Enumerable.Range(old, Math.Max(0, cells - old)).ToList();
            return rack with
            {
                CellLengths = Resized(rack.CellLengths),
                Lines = rack.Lines.Select(line => line with { Cells = Resized(line.Cells), OtherPosts = Posts(line.OtherPosts) }).ToArray(),
                Aisles = rack.Aisles.Select(aisle => aisle with { Floors = Resized(aisle.Floors) }).ToArray(),
                Overrides = rack.Overrides.Where(one => one.Cell < cells)
                    .Concat(added.SelectMany(cell => rack.Overrides.Where(one => one.Cell == old - 1).Select(one => one with { Cell = cell }))).ToArray(),
                Openings = rack.Openings.Where(one => one.Cell < cells)
                    .Concat(added.SelectMany(cell => rack.Openings.Where(one => one.Cell == old - 1 && one.End is MezzanineEnd.Wall or MezzanineEnd.Mezzanine).Select(one => one with { Cell = cell }))).ToArray(),
                Accesses = rack.Accesses.Select(one => MezzanineRules.IsAtSide(one) ? one : one with { At = Math.Min(one.At, cells - 1) }).ToArray(),
            };
        }

        /// <summary>The length of the larguero of some cells; the one of the mezzanine leaves the cell with no length of its own.</summary>
        public static MezzanineRack WithCellLength(MezzanineRack rack, IReadOnlyCollection<int> cells, double length) => rack with
        {
            CellLengths = rack.CellLengths.Select((old, cell) => !cells.Contains(cell) ? old : length == rack.BeamLength ? null : length).ToArray(),
        };

        /// <summary>The depth of the racks: the ones that had the old one take the new.</summary>
        public static MezzanineRack WithDepth(MezzanineRack rack, double depth) => rack with
        {
            Depth = depth, Lines = rack.Lines.Select(line => line.Depth == rack.Depth ? line with { Depth = depth } : line).ToArray(),
        };

        // ------------------------------------------------------------------ the lines

        public static MezzanineRack WithLine(MezzanineRack rack, int line, Func<MezzanineLine, MezzanineLine> change) => rack with { Lines = At(rack.Lines, line, change) };

        /// <summary>The run of fronts of a line: the cells of the run that had none take the type of its first front; the others end empty.</summary>
        public static MezzanineRack WithSpan(MezzanineRack rack, int line, int first, int count)
        {
            first = Math.Clamp(first, 0, rack.CellCount - 1);
            var one = rack.Lines[line];
            var standard = one.Cells.FirstOrDefault(cell => cell != null) ?? EmptyCellOf(rack, one.Kind);
            return Tidy(WithLine(rack, line, old => old with { Cells = old.Cells.Select((cell, at) => at >= first && at < first + count ? cell ?? standard : null).ToArray() }));
        }

        /// <summary>A rack becomes a line of posts, or the other way around; its fronts keep their place and its largueros are the ones of the rule again.</summary>
        public static MezzanineRack WithKind(MezzanineRack rack, int line, MezzanineLineKind kind)
        {
            if (rack.Lines[line].Kind == kind) return rack;
            var frame = MezzanineRules.FramesFor(rack, kind)[0].Id;
            var changed = WithLine(rack, line, old => old with
            {
                Kind = kind, FrameId = frame, OtherFrameId = frame, OtherPosts = Array.Empty<int>(), Cells = old.Cells.Select(cell => cell == null ? null : EmptyCellOf(rack, kind)).ToArray(),
            });
            return Without(changed, rack.Lines[line].Id);
        }

        // What was chosen for the faces of a line goes with it.
        private static MezzanineRack Without(MezzanineRack rack, int id) => rack with
        {
            Overrides = rack.Overrides.Where(one => one.LineId != id).ToArray(), Openings = rack.Openings.Where(one => one.LineId != id).ToArray(),
        };

        /// <summary>A new line at the end, whole; the aisle before it is as the last one was, with every floor.</summary>
        public static MezzanineRack AddLine(MezzanineRack rack, MezzanineLineKind kind)
        {
            var frames = MezzanineRules.FramesFor(rack, kind);
            return Append(rack, new MezzanineLine(NextLineId(rack), NextLineName(rack, kind), kind, Enumerable.Repeat(EmptyCellOf(rack, kind), rack.CellCount).ToArray(),
                frames[0].Id, rack.Depth, true, true, Array.Empty<int>(), frames[Math.Min(1, frames.Count - 1)].Id));
        }

        /// <summary>The same line again at the end, with what was chosen for its faces; a rack of several fondos, with all of them. The same mezzanine when they do not fit.</summary>
        public static MezzanineRack RepeatLine(MezzanineRack rack, int line)
        {
            var (first, last) = MezzanineRules.RackOf(rack, line);
            if (rack.Lines.Count + last - first + 1 > MezzanineRules.MaxLines) return rack;
            var name = NextLineName(rack, rack.Lines[line].Kind);
            var result = rack;
            for (var at = first; at <= last; at++)
            {
                var copy = rack.Lines[at] with { Id = NextLineId(result), Name = at == first ? name : FondoName(result, name) };
                result = at == first ? Append(result, copy) : Inserted(result, copy, rack.Aisles[at]);
                result = WithFacesOf(result, rack.Lines[at].Id, copy.Id);
            }

            return result;
        }

        // What was chosen for the faces of a line, in another one too.
        private static MezzanineRack WithFacesOf(MezzanineRack rack, int from, int to) => rack with
        {
            Overrides = rack.Overrides.Concat(rack.Overrides.Where(one => one.LineId == from).Select(one => one with { LineId = to })).ToArray(),
            Openings = rack.Openings.Concat(rack.Openings.Where(one => one.LineId == from).Select(one => one with { LineId = to })).ToArray(),
        };

        private static MezzanineRack Append(MezzanineRack rack, MezzanineLine line)
        {
            if (rack.Lines.Count >= MezzanineRules.MaxLines) return rack;
            var last = rack.Aisles.Skip(1).Take(rack.Lines.Count - 1).LastOrDefault(one => one.Use == MezzanineAisleUse.Aisle);
            return Inserted(rack, line, last != null ? last with { Floors = AllFloors(rack) } : Between(rack, MezzanineAisleUse.Aisle, DefaultAisle));
        }

        // A line at the end, or after another, with what there is before it. The stairs and gates of after it move with their line or their aisle.
        private static MezzanineRack Inserted(MezzanineRack rack, MezzanineLine line, MezzanineAisle before, int? after = null)
        {
            var at = (after ?? rack.Lines.Count - 1) + 1;
            return rack with
            {
                Lines = rack.Lines.Take(at).Append(line).Concat(rack.Lines.Skip(at)).ToArray(),
                LastLineId = Math.Max(rack.LastLineId, line.Id),
                Aisles = rack.Aisles.Take(at).Append(before).Concat(rack.Aisles.Skip(at)).ToArray(),
                Accesses = rack.Accesses.Select(one => MezzanineRules.IsAtSide(one) && one.At >= at ? one with { At = one.At + 1 } : one).ToArray(),
            };
        }

        private static MezzanineAisle Between(MezzanineRack rack, MezzanineAisleUse use, double width) => new MezzanineAisle(width, use, MezzanineAisleSupport.Joists, DefaultJoists, AllFloors(rack))
        {
            Left = Enumerable.Repeat(MezzanineEnd.Railing, rack.FloorCount).ToArray(), Right = Enumerable.Repeat(MezzanineEnd.Railing, rack.FloorCount).ToArray(),
        };

        private static IReadOnlyList<IReadOnlyList<bool>> AllFloors(MezzanineRack rack) =>
            Enumerable.Range(0, rack.CellCount).Select(_ => (IReadOnlyList<bool>)Enumerable.Repeat(true, rack.FloorCount).ToArray()).ToArray();

        private const double DefaultAisle = 38.4;

        /// <summary>The cargadores of an aisle, or of the racks, when nobody has said others: four in each front.</summary>
        public static MezzanineJoists DefaultJoists { get; } = new MezzanineJoists(false, 4, 18);

        /// <summary>How many fondos some racks have: each one that is added is as the last one, joined to it with separators, and the ones that go are the last.</summary>
        /// <param name="lines">Any line of each rack.</param>
        public static MezzanineRack WithFondos(MezzanineRack rack, IReadOnlyCollection<int> lines, int count)
        {
            foreach (var id in lines.Select(line => rack.Lines[line].Id).ToList())
                if (MezzanineViews.LineOf(rack, id) is >= 0 and var line && rack.Lines[line].Kind == MezzanineLineKind.Rack) rack = WithFondos(rack, line, count);
            return rack;
        }

        private static MezzanineRack WithFondos(MezzanineRack rack, int line, int count)
        {
            var (first, last) = MezzanineRules.RackOf(rack, line);
            for (; last - first + 1 > Math.Max(1, count); last--) rack = RemoveLine(rack, last);
            for (; last - first + 1 < count && rack.Lines.Count < MezzanineRules.MaxLines; last++)
            {
                var one = rack.Lines[last];
                var copy = one with { Id = NextLineId(rack), Name = FondoName(rack, rack.Lines[first].Name) };
                var before = last > first ? rack.Aisles[last] : Between(rack, MezzanineAisleUse.Separator, SelectiveRackDefaults.DefaultSeparator);
                rack = WithFace(WithFace(Inserted(rack, copy, before, last), MezzanineFace.Down, one.Id, null), MezzanineFace.Down, one.Id, copy.Id, rack);
            }

            return rack;
        }

        // A face of a line: without what was chosen for it or, from another mezzanine, with what it had there given to another line. The first and the last fondo of a rack
        // are the ones that have its faces.
        private static MezzanineRack WithFace(MezzanineRack rack, MezzanineFace side, int line, int? to, MezzanineRack from = null)
        {
            bool IsIt(int id, MezzanineFace face) => id == line && face == side;
            return to == null
                ? rack with { Overrides = rack.Overrides.Where(one => !IsIt(one.LineId, one.Face)).ToArray(), Openings = rack.Openings.Where(one => !IsIt(one.LineId, one.Face)).ToArray() }
                : rack with
                {
                    Overrides = rack.Overrides.Concat(from.Overrides.Where(one => IsIt(one.LineId, one.Face)).Select(one => one with { LineId = to.Value })).ToArray(),
                    Openings = rack.Openings.Concat(from.Openings.Where(one => IsIt(one.LineId, one.Face)).Select(one => one with { LineId = to.Value })).ToArray(),
                };
        }

        /// <summary>
        /// The mezzanine without a line nor the aisle before it (after it, for the first one, and for the first fondo of a rack, whose other ones stay where it was); the
        /// last line stays. The fondo beside the first or the last one of a rack takes what was chosen for that face of the rack, and the stairs and gates beside it.
        /// </summary>
        public static MezzanineRack RemoveLine(MezzanineRack rack, int line)
        {
            if (rack.Lines.Count < 2) return rack;
            var fondos = MezzanineRules.RackOf(rack, line);
            var (isFirstFondo, isLastFondo) = (fondos.First == line && fondos.Last > line, fondos.Last == line && fondos.First < line);
            var (aisle, last) = (isFirstFondo ? line + 1 : Math.Max(1, line), rack.Lines.Count - 2);
            MezzanineAccess Moved(MezzanineAccess one) => !MezzanineRules.IsAtSide(one) ? one
                : !one.InAisle ? one with { At = Math.Min(one.At > line || (one.At == line && isLastFondo) ? one.At - 1 : one.At, last) }
                : last == 0 ? one with { At = 0, InAisle = false } // a single line has no aisles
                : one with { At = Math.Min(one.At > aisle ? one.At - 1 : one.At, last) };
            var less = Without(rack, rack.Lines[line].Id) with
            {
                Lines = rack.Lines.Where((_, at) => at != line).ToArray(),
                Aisles = rack.Aisles.Where((_, at) => at != aisle).ToArray(),
                Accesses = rack.Accesses.Select(Moved).ToArray(),
            };
            if (!isFirstFondo && !isLastFondo) return less;
            var (face, heir) = isFirstFondo ? (MezzanineFace.Up, rack.Lines[line + 1].Id) : (MezzanineFace.Down, rack.Lines[line - 1].Id);
            return Tidy(WithFace(WithFace(less, face, heir, null), face, rack.Lines[line].Id, heir, rack));
        }

        /// <summary>
        /// A line before the one that was before it, with the stairs and gates beside each one; a rack goes with all its fondos, over all the ones of the other. The aisle
        /// between them stays, with its own stairs and gates.
        /// </summary>
        public static MezzanineRack MoveLineUp(MezzanineRack rack, int line)
        {
            var (first, last) = MezzanineRules.RackOf(rack, line);
            if (first <= 0) return rack;
            var (before, _) = MezzanineRules.RackOf(rack, first - 1);
            var (up, down) = (last - first + 1, first - before); // the lines that go up, and the ones that go down
            int OfLine(int at) => at >= first && at <= last ? at - down : at >= before && at < first ? at + up : at;
            int OfAisle(int at) => at == first ? before + up : at > first && at <= last ? at - down : at > before && at < first ? at + up : at;
            T[] Moved<T>(IReadOnlyList<T> list, Func<int, int> to)
            {
                var moved = new T[list.Count];
                for (var at = 0; at < moved.Length; at++) moved[to(at)] = list[at];
                return moved;
            }

            return rack with
            {
                Lines = Moved(rack.Lines, OfLine),
                Aisles = Moved(rack.Aisles, OfAisle),
                Accesses = rack.Accesses.Select(one => !MezzanineRules.IsAtSide(one) ? one : one with { At = one.InAisle ? OfAisle(one.At) : OfLine(one.At) }).ToArray(),
            };
        }

        // ------------------------------------------------------------------ the fronts of the matrix

        /// <summary>The type of some fronts, null for no front; in a line of posts anything but null is its post with its larguero.</summary>
        public static MezzanineRack WithFronts(MezzanineRack rack, IReadOnlyCollection<(int Line, int Cell)> fronts, string typeId) => Tidy(rack with
        {
            Lines = rack.Lines.Select((line, at) => !fronts.Any(front => front.Line == at) ? line : line with
            {
                Cells = line.Cells.Select((old, cell) => !fronts.Contains((at, cell)) ? old : typeId == null ? null : line.Kind == MezzanineLineKind.Posts ? MezzanineRack.PostCell : typeId).ToArray(),
            }).ToArray(),
        });

        /// <summary>The larguero of some faces at a floor; null for the one of the rule.</summary>
        public static MezzanineRack WithBeam(MezzanineRack rack, IReadOnlyCollection<(int Line, int Cell)> fronts, int floor, MezzanineFace face, MezzanineBeam? beam)
        {
            var places = fronts.Where(front => MezzanineRules.Has(rack, front.Line, front.Cell)).Select(front => (rack.Lines[front.Line].Id, front.Cell)).ToHashSet();
            var kept = rack.Overrides.Where(one => one.Floor != floor || one.Face != face || !places.Contains((one.LineId, one.Cell)));
            return rack with { Overrides = (beam == null ? kept : kept.Concat(places.Select(place => new MezzanineBeamOverride(place.Id, place.Cell, floor, face, beam.Value)))).ToArray() };
        }

        /// <summary>What there is at some faces of fronts at a floor, or at the ground; the railing is what they have when nothing is said.</summary>
        public static MezzanineRack WithFrontEnd(MezzanineRack rack, IReadOnlyCollection<(int Line, int Cell, MezzanineFace Face)> places, int floor, MezzanineEnd end)
        {
            var there = places.Where(place => MezzanineRules.Has(rack, place.Line, place.Cell)).Select(place => (rack.Lines[place.Line].Id, place.Cell, place.Face)).ToHashSet();
            var kept = rack.Openings.Where(one => one.Floor != floor || !there.Contains((one.LineId, one.Cell, one.Face)));
            return rack with { Openings = (end == MezzanineEnd.Railing ? kept : kept.Concat(there.Select(place => new MezzanineOpening(place.Id, place.Cell, floor, place.Face, end)))).ToArray() };
        }

        // ------------------------------------------------------------------ the floors and the aisles

        /// <summary>
        /// One more floor over the last, as far from it as that one from the one below. The types take under it the levels they had above the last floor or, with
        /// none there, the ones under it; every aisle takes the floor where it has the last one, with the same at its ends and at the faces of the fronts, and the same railing
        /// goes over it.
        /// </summary>
        public static MezzanineRack AddFloor(MezzanineRack rack)
        {
            if (rack.FloorCount >= MezzanineRules.MaxFloors) return rack;
            var last = rack.FloorCount - 1;
            var step = rack.Floors[last].Height - (last > 0 ? rack.Floors[last - 1].Height : 0.0);
            return rack with
            {
                Floors = rack.Floors.Append(rack.Floors[last] with { Height = Math.Round(rack.Floors[last].Height + (step > 0.0 ? step : rack.Floors[0].Height), 2) }).ToArray(),
                Types = rack.Types.Select(type => type with
                {
                    Sections = type.Sections.Take(last + 1).Append(type.Sections[last + 1].Count > 0 ? type.Sections[last + 1] : StartingAt(type.Sections[last], last + 1))
                        .Append(Array.Empty<MezzanineLevel>()).ToArray(),
                    Inside = type.Inside.Append(MezzanineInside.Automatic).ToArray(),
                }).ToArray(),
                Aisles = rack.Aisles.Select(aisle => aisle with
                {
                    Floors = aisle.Floors.Select(cell => (IReadOnlyList<bool>)cell.Append(cell[last]).ToArray()).ToArray(),
                    Left = aisle.Left.Append(aisle.Left[last]).ToArray(), Right = aisle.Right.Append(aisle.Right[last]).ToArray(),
                }).ToArray(),
                Openings = rack.Openings.Concat(rack.Openings.Where(one => one.Floor == last).Select(one => one with { Floor = last + 1 })).ToArray(),
                Railing = rack.Railing with { Levels = rack.Railing.Levels.Append(rack.Railing.Levels[last + 1]).ToArray() },
            };
        }

        /// <summary>The mezzanine without a floor: the levels that were under it go with it. The only one stays.</summary>
        public static MezzanineRack RemoveFloor(MezzanineRack rack, int floor)
        {
            if (rack.FloorCount < 2) return rack;
            IReadOnlyList<T> Without<T>(IReadOnlyList<T> list) => list.Where((_, at) => at != floor).ToArray();
            int Moved(int number) => Math.Min(number > floor + 1 ? number - 1 : number, rack.FloorCount - 1);
            return rack with
            {
                Floors = Without(rack.Floors),
                Types = rack.Types.Select(type => type with { Sections = Without(type.Sections), Inside = Without(type.Inside) }).ToArray(),
                Aisles = rack.Aisles.Select(aisle => aisle with { Floors = aisle.Floors.Select(Without).ToArray(), Left = Without(aisle.Left), Right = Without(aisle.Right) }).ToArray(),
                Railing = rack.Railing with { Levels = rack.Railing.Levels.Where((_, at) => at != floor + 1).ToArray() },
                Overrides = rack.Overrides.Where(one => one.Floor != floor).Select(one => one.Floor > floor ? one with { Floor = one.Floor - 1 } : one).ToArray(),
                Openings = rack.Openings.Where(one => one.Floor != floor).Select(one => one.Floor > floor ? one with { Floor = one.Floor - 1 } : one).ToArray(),
                Accesses = rack.Accesses.Select(one => Placed(one with { From = Moved(one.From), To = Moved(one.To) })).ToArray(),
            };
        }

        public static MezzanineRack WithFloor(MezzanineRack rack, int floor, Func<MezzanineFloor, MezzanineFloor> change) => rack with { Floors = At(rack.Floors, floor, change) };

        /// <summary>What the railing has over a floor, or over the ground (<see cref="MezzanineRails.Ground"/>).</summary>
        public static MezzanineRack WithRailLevel(MezzanineRack rack, int floor, Func<MezzanineRailLevel, MezzanineRailLevel> change) =>
            rack with { Railing = rack.Railing with { Levels = At(rack.Railing.Levels, floor + 1, change) } };

        public static MezzanineRack WithAisle(MezzanineRack rack, int aisle, Func<MezzanineAisle, MezzanineAisle> change) => rack with { Aisles = At(rack.Aisles, aisle, change) };

        /// <summary>The cargadores of every aisle; the edges of the mezzanine have none.</summary>
        public static MezzanineRack WithJoists(MezzanineRack rack, Func<MezzanineJoists, MezzanineJoists> change) => rack with
        {
            Aisles = rack.Aisles.Select((aisle, at) => MezzanineRules.IsEdge(rack, at) ? aisle : aisle with { Joists = change(aisle.Joists) }).ToArray(),
        };

        /// <summary>What there is at the left or the right end of some aisles, at some floors.</summary>
        public static MezzanineRack WithAisleEnds(MezzanineRack rack, IReadOnlyCollection<int> aisles, MezzanineSide side, IReadOnlyCollection<int> floors, MezzanineEnd end)
        {
            IReadOnlyList<MezzanineEnd> Changed(IReadOnlyList<MezzanineEnd> ends) => ends.Select((old, floor) => floors.Contains(floor) ? end : old).ToArray();
            return rack with
            {
                Aisles = rack.Aisles.Select((aisle, at) => !aisles.Contains(at) ? aisle : side == MezzanineSide.Left ? aisle with { Left = Changed(aisle.Left) } : aisle with { Right = Changed(aisle.Right) }).ToArray(),
            };
        }

        /// <summary>Puts or takes a floor of some cells of the aisles.</summary>
        public static MezzanineRack WithAisleFloor(MezzanineRack rack, IReadOnlyCollection<(int Aisle, int Cell)> cells, int floor, bool on) => rack with
        {
            Aisles = rack.Aisles.Select((aisle, at) => !cells.Any(cell => cell.Aisle == at) ? aisle : aisle with
            {
                Floors = aisle.Floors.Select((one, cell) => cells.Contains((at, cell)) ? At(one, floor, _ => on) : one).ToArray(),
            }).ToArray(),
        };

        // ------------------------------------------------------------------ the types of front

        public static MezzanineRack WithType(MezzanineRack rack, string id, Func<MezzanineFrontType, MezzanineFrontType> change) => rack with
        {
            Types = rack.Types.Select(type => type.Id == id ? change(type) : type).ToArray(),
        };

        /// <summary>A new type of front at the end: a copy of <paramref name="source"/>, or one with three levels under each floor.</summary>
        public static (MezzanineRack Rack, string Id) AddType(MezzanineRack rack, MezzanineFrontType source = null)
        {
            var id = NewId("m", rack.Types.Select(type => type.Id));
            var number = Enumerable.Range(1, 2 * rack.Types.Count + 1).Select(one => one.ToString(CultureInfo.InvariantCulture))
                .First(one => rack.Types.All(type => type.Code != one && (source != null || !Same(type.Name, "Módulo " + one))));
            var type = source == null
                ? new MezzanineFrontType(id, "Módulo " + number, number, 0, null, Enumerable.Range(0, rack.FloorCount)
                    .Select(section => Enumerable.Range(0, 3).Select(i => new MezzanineLevel(i > 0 ? 30 : FirstAt(section), MezzanineBeam.Step, 3, MezzanineSurface.Grating)).ToArray())
                    .Append(Array.Empty<MezzanineLevel>()).ToArray(), Enumerable.Repeat(MezzanineInside.Automatic, rack.FloorCount).ToArray())
                : source with { Id = id, Name = CopyOf(source.Name, rack.Types.Select(one => one.Name)), Code = number };
            return (rack with { Types = rack.Types.Append(type with { Color = rack.Types.Max(one => one.Color) + 1 }).ToArray() }, id);
        }

        /// <summary>A copy of the type of the first of some fronts, of their own.</summary>
        public static (MezzanineRack Rack, string Id) WithOwnType(MezzanineRack rack, IReadOnlyCollection<(int Line, int Cell)> fronts)
        {
            var racks = fronts.Where(front => rack.Lines[front.Line].Kind == MezzanineLineKind.Rack).ToList();
            var source = racks.Select(front => MezzanineRules.TypeAt(rack, front.Line, front.Cell)).FirstOrDefault(type => type != null);
            if (source == null) return (rack, null);
            var (added, id) = AddType(rack, source);
            return (WithFronts(added, racks, id), id);
        }

        /// <summary>The mezzanine without a type that no front uses; the last one stays.</summary>
        public static MezzanineRack RemoveType(MezzanineRack rack, string id) =>
            rack.Types.Count < 2 || !(MezzanineRules.TypeOf(rack, id) is MezzanineFrontType type) || MezzanineRules.UsesOf(rack, type) > 0
                ? rack : rack with { Types = rack.Types.Where(one => one.Id != id).ToArray() };

        public static MezzanineRack WithLevel(MezzanineRack rack, string id, int section, int level, Func<MezzanineLevel, MezzanineLevel> change) =>
            WithSection(rack, id, section, levels => At(levels, level, change));

        /// <summary>One more level at the top of a section, as the last one it has.</summary>
        public static MezzanineRack AddLevel(MezzanineRack rack, string id, int section) => WithSection(rack, id, section, levels => levels
            .Append(levels.Count > 0 ? levels[levels.Count - 1] : new MezzanineLevel(FirstAt(section), MezzanineBeam.Step, 3, MezzanineSurface.Grating)).ToArray());

        public static MezzanineRack RemoveLevel(MezzanineRack rack, string id, int section, int level) =>
            WithSection(rack, id, section, levels => levels.Where((_, at) => at != level).ToArray());

        /// <summary>The levels of a section under a floor at one distance from each other, up to the floor, in steps of the post; the first one stays.</summary>
        public static MezzanineRack SpreadLevels(MezzanineRack rack, MezzanineGrid grid, string id, int section)
        {
            if (section >= rack.FloorCount) return rack;
            var room = MezzanineRules.FloorY(rack, grid, section) - (section == 0 ? grid.Base : MezzanineRules.FloorY(rack, grid, section - 1));
            return WithSection(rack, id, section, levels =>
            {
                if (levels.Count < 2) return levels;
                var step = Math.Max(grid.Pitch, Math.Floor((room - grid.Step(levels[0].Separation)) / levels.Count / grid.Pitch + 1e-9) * grid.Pitch);
                return levels.Select((level, at) => at == 0 ? level : level with { Separation = step }).ToArray();
            });
        }

        /// <summary>The levels of a section in the ones under every other floor; the first one starts as each section does.</summary>
        public static MezzanineRack CopySection(MezzanineRack rack, string id, int section) => WithType(rack, id, type => type with
        {
            Sections = type.Sections.Select((levels, at) => at == section || at == rack.FloorCount ? levels : StartingAt(type.Sections[section], at)).ToArray(),
        });

        /// <summary>The levels of a source in a type, with the link; null keeps the levels it has as its own.</summary>
        public static MezzanineRack WithSource(MezzanineRack rack, MezzanineGrid grid, string id, MezzanineLevelSet set) => WithType(rack, id, type => set == null
            ? type with { Source = null, SourceLevels = Array.Empty<MezzanineSourceLevel>() }
            : type with { Source = set.Source, SourceLevels = set.Levels, Sections = MezzanineSources.SectionsOf(rack, grid, set.Levels) });

        /// <summary>
        /// The linked types cut again by the floors as they are now: the heights their sources gave stay, whatever was done to the floors. The same mezzanine when
        /// nothing changes.
        /// </summary>
        public static MezzanineRack WithLinkedLevels(MezzanineRack rack, MezzanineGrid grid)
        {
            foreach (var type in rack.Types.Where(type => type.Source != null && type.SourceLevels.Count > 0).ToList())
                if (MezzanineSources.SectionsOf(rack, grid, type.SourceLevels) is var now && !AreSame(now, type.Sections)) rack = WithType(rack, type.Id, one => one with { Sections = now });
            return rack;
        }

        /// <summary>
        /// The linked types with the levels (and the name) their sources have now, and the names of the ones whose levels changed. A type whose source is not among
        /// them keeps the levels it has.
        /// </summary>
        public static (MezzanineRack Rack, IReadOnlyList<string> Changed) FollowSources(MezzanineRack rack, MezzanineGrid grid, IReadOnlyList<MezzanineLevelSet> sets)
        {
            var changed = new List<string>();
            foreach (var type in rack.Types.Where(type => type.Source != null).ToList())
            {
                if (!(MezzanineSources.Find(sets, type.Source) is MezzanineLevelSet set)) continue;
                if (set.Source == type.Source && set.Levels.SequenceEqual(type.SourceLevels)) continue;
                rack = WithSource(rack, grid, type.Id, set);
                if (!AreSame(MezzanineRules.TypeOf(rack, type.Id).Sections, type.Sections)) changed.Add(type.Name);
            }

            return (rack, changed);
        }

        private static bool AreSame(IReadOnlyList<IReadOnlyList<MezzanineLevel>> one, IReadOnlyList<IReadOnlyList<MezzanineLevel>> other) =>
            one.Count == other.Count && one.Zip(other, (levels, others) => levels.SequenceEqual(others)).All(same => same);

        private static MezzanineRack WithSection(MezzanineRack rack, string id, int section, Func<IReadOnlyList<MezzanineLevel>, IReadOnlyList<MezzanineLevel>> change) =>
            WithType(rack, id, type => type with { Sections = At(type.Sections, section, change) });

        private static double FirstAt(int section) => section == 0 ? MezzanineRules.FirstSeparation : MezzanineRules.SeparationOverFloor;

        private static IReadOnlyList<MezzanineLevel> StartingAt(IReadOnlyList<MezzanineLevel> levels, int section) =>
            levels.Select((level, at) => at == 0 ? level with { Separation = FirstAt(section) } : level).ToArray();

        // ------------------------------------------------------------------ cabeceras and posts

        public static MezzanineRack WithFrame(MezzanineRack rack, string id, Func<MezzanineFrame, MezzanineFrame> change)
        {
            IReadOnlyList<MezzanineFrame> Changed(IReadOnlyList<MezzanineFrame> frames) => frames.Select(frame => frame.Id == id ? change(frame) : frame).ToArray();
            return rack with { Frames = Changed(rack.Frames), Posts = Changed(rack.Posts) };
        }

        public static MezzanineRack DuplicateFrame(MezzanineRack rack, string id)
        {
            IReadOnlyList<MezzanineFrame> With(IReadOnlyList<MezzanineFrame> frames) => frames.FirstOrDefault(frame => frame.Id == id) is MezzanineFrame one
                ? frames.Append(one with { Id = NewId("c", rack.Frames.Concat(rack.Posts).Select(frame => frame.Id)), Name = CopyOf(one.Name, rack.Frames.Concat(rack.Posts).Select(frame => frame.Name)) }).ToArray() : frames;
            return rack with { Frames = With(rack.Frames), Posts = With(rack.Posts) };
        }

        /// <summary>Whether a cabecera can go: no line names it and it is not the only one of its kind.</summary>
        public static bool CanRemoveFrame(MezzanineRack rack, string id)
        {
            var kind = rack.Posts.Any(post => post.Id == id) ? MezzanineLineKind.Posts : MezzanineLineKind.Rack;
            return MezzanineRules.FramesFor(rack, kind).Count > 1
                && !rack.Lines.Any(line => line.Kind == kind && (line.FrameId == id || (line.OtherPosts.Count > 0 && line.OtherFrameId == id)));
        }

        public static MezzanineRack RemoveFrame(MezzanineRack rack, string id)
        {
            if (!CanRemoveFrame(rack, id)) return rack;
            IReadOnlyList<MezzanineFrame> Without(IReadOnlyList<MezzanineFrame> frames) => frames.Where(frame => frame.Id != id).ToArray();
            return rack with
            {
                Frames = Without(rack.Frames),
                Posts = Without(rack.Posts),
                Lines = rack.Lines.Select(line => line.OtherFrameId == id ? line with { OtherFrameId = line.FrameId } : line).ToArray(),
            };
        }

        /// <summary>The numbers of a text like «1, 13», sorted, the ones from 1 to <paramref name="max"/>.</summary>
        public static IReadOnlyList<int> PostsOf(string text, int max) => Regex.Matches(text ?? string.Empty, "[0-9]+")
            .Select(match => int.TryParse(match.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : 0).Where(number => number >= 1 && number <= max).Distinct().OrderBy(number => number).ToArray();

        // ------------------------------------------------------------------ stairs and gates

        /// <summary>A stair or a gate from the ground to Floor 1 at the left end of the first aisle, or beside the first line where there are none.</summary>
        public static MezzanineRack AddAccess(MezzanineRack rack, MezzanineAccessKind kind)
        {
            var stair = kind == MezzanineAccessKind.Stair;
            var aisle = FirstAisle(rack);
            var name = stair ? "Escalera " : "Puerta de tarima ";
            var number = Enumerable.Range(1, rack.Accesses.Count + 1).First(at => rack.Accesses.All(one => !Same(one.Name, name + at.ToString(CultureInfo.InvariantCulture))));
            return rack with
            {
                Accesses = rack.Accesses.Append(new MezzanineAccess(NewId("e", rack.Accesses.Select(one => one.Id)), kind,
                    name + number.ToString(CultureInfo.InvariantCulture), MezzanineSide.Left, aisle, 0, 1, stair ? 40 : 60) { InAisle = aisle > 0 }).ToArray(),
            };
        }

        // The first one that is not a separator; 0 where there is none.
        private static int FirstAisle(MezzanineRack rack) => Enumerable.Range(1, rack.Lines.Count - 1).FirstOrDefault(at => rack.Aisles[at].Use == MezzanineAisleUse.Aisle);

        public static MezzanineRack RemoveAccess(MezzanineRack rack, string id) => rack with { Accesses = rack.Accesses.Where(one => one.Id != id).ToArray() };

        /// <summary>
        /// Changes an access; from the left or the right to the top or the bottom, or back, it starts at the first cell or aisle, and the floor it leaves from is
        /// always under the one it arrives at.
        /// </summary>
        public static MezzanineRack WithAccess(MezzanineRack rack, string id, Func<MezzanineAccess, MezzanineAccess> change) => rack with
        {
            Accesses = rack.Accesses.Select(old =>
            {
                if (old.Id != id) return old;
                var one = change(old);
                if (MezzanineRules.IsAtSide(one) != MezzanineRules.IsAtSide(old))
                {
                    var aisle = MezzanineRules.IsAtSide(one) ? FirstAisle(rack) : 0;
                    one = one with { At = aisle, InAisle = aisle > 0 };
                }

                if (one.From != old.From && one.To <= one.From) one = one with { To = one.From + 1 };
                return Placed(one);
            }).ToArray(),
        };

        private static MezzanineAccess Placed(MezzanineAccess access)
        {
            var to = Math.Max(1, access.To);
            return access with { To = to, From = Math.Min(access.From, to - 1) };
        }

        // ------------------------------------------------------------------ helpers

        private static string EmptyCellOf(MezzanineRack rack, MezzanineLineKind kind) => kind == MezzanineLineKind.Posts ? MezzanineRack.PostCell : rack.Types[0].Id;

        // What was chosen for the faces of a front goes with it.
        private static MezzanineRack Tidy(MezzanineRack rack)
        {
            var lines = rack.Lines.ToDictionary(line => line.Id);
            bool Has(int line, int cell) => lines[line].Cells[cell] != null;
            return rack.Overrides.All(one => Has(one.LineId, one.Cell)) && rack.Openings.All(one => Has(one.LineId, one.Cell)) ? rack : rack with
            {
                Overrides = rack.Overrides.Where(one => Has(one.LineId, one.Cell)).ToArray(), Openings = rack.Openings.Where(one => Has(one.LineId, one.Cell)).ToArray(),
            };
        }

        private static IReadOnlyList<T> At<T>(IReadOnlyList<T> list, int index, Func<T, T> change) => list.Select((one, at) => at == index ? change(one) : one).ToArray();

        private static int NextLineId(MezzanineRack rack) => Math.Max(rack.LastLineId, rack.Lines.Max(line => line.Id)) + 1;

        private static bool Same(string one, string other) => string.Equals(one, other, StringComparison.OrdinalIgnoreCase);

        // «X (copia)», «X (copia 2)»…: the first one that nothing is called.
        private static string CopyOf(string name, IEnumerable<string> taken)
        {
            var known = taken.ToHashSet(StringComparer.OrdinalIgnoreCase);
            name = Regex.Replace(name, @" \(copia( [0-9]+)?\)$", string.Empty);
            for (var index = 1; ; index++)
                if (name + (index == 1 ? " (copia)" : " (copia " + index.ToString(CultureInfo.InvariantCulture) + ")") is string copy && !known.Contains(copy)) return copy;
        }

        // The first free of A, B… Z, AA, AB… for a rack and of P1, P2… for a line of posts.
        private static string NextLineName(MezzanineRack rack, MezzanineLineKind kind)
        {
            for (var index = 0; ; index++)
            {
                var name = kind == MezzanineLineKind.Posts ? "P" + (index + 1).ToString(CultureInfo.InvariantCulture)
                    : index < 26 ? ((char)('A' + index)).ToString() : ((char)('A' + index / 26 - 1)).ToString() + (char)('A' + index % 26);
                if (rack.Lines.All(line => !string.Equals(line.Name, name, StringComparison.OrdinalIgnoreCase))) return name;
            }
        }

        // «A-2», «A-3»…: the first one that no line is called, after the whole name of the first fondo, as «R-1» may be what another rack is called. One so long that it does not fit in its box takes the name of a new rack.
        private static string FondoName(MezzanineRack rack, string first)
        {
            for (var fondo = 2; ; fondo++)
                if (first + "-" + fondo.ToString(CultureInfo.InvariantCulture) is string one && rack.Lines.All(line => !Same(line.Name, one))) return one.Length <= MaxLineName ? one : NextLineName(rack, MezzanineLineKind.Rack);
        }

        private static string NewId(string prefix, IEnumerable<string> taken)
        {
            var known = taken.ToHashSet(StringComparer.Ordinal);
            for (var index = known.Count + 1; ; index++)
                if (prefix + index.ToString(CultureInfo.InvariantCulture) is string id && !known.Contains(id)) return id;
        }
    }
}

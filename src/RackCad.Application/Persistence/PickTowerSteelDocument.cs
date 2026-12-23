using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.Persistence
{
    /// <summary>
    /// I-79 (Lote 16, ADR-0088): the steel of the tunnels of a tower, in the field <c>Steel</c> of its document; written only when it is not
    /// <see cref="PickTowerSteel.Off"/>. Its names on disk, and the ones of its pieces, are FROZEN. The frames and the beams it took are written as the
    /// templates of the drawing write them (<see cref="SteelFrameContentDocument"/>, <see cref="SteelBeamContentDocument"/>), so they are read the same.
    /// It is a field of the tower itself, so a build that does not know it keeps it untouched in a load and save.
    /// </summary>
    public sealed class PickTowerSteelDocument
    {
        public bool? IsOn { get; set; }

        public PickTowerTunnelSupport? Support { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public PickTowerFrameChoiceDocument Frame { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public PickTowerBeamChoiceDocument Beam { get; set; }

        public PickTowerTunnelMeasure? Measure { get; set; }

        public double? InsideWidth { get; set; }

        public int? Ties { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public PickTowerBeamChoiceDocument Tie { get; set; }

        public PickTowerTransferClear? UnderTransfer { get; set; }

        public List<PickTowerCrossSteelDocument> Cross { get; set; }

        internal static PickTowerSteelDocument FromDomain(PickTowerSteel steel) => steel == null || steel.Equals(PickTowerSteel.Off) ? null : new PickTowerSteelDocument
        {
            IsOn = steel.IsOn,
            Support = steel.Support,
            Frame = PickTowerFrameChoiceDocument.FromDomain(steel.Frame),
            Beam = PickTowerBeamChoiceDocument.FromDomain(steel.Beam),
            Measure = steel.Measure,
            InsideWidth = steel.InsideWidth,
            Ties = steel.Ties,
            Tie = PickTowerBeamChoiceDocument.FromDomain(steel.Tie),
            UnderTransfer = steel.UnderTransfer,
            Cross = (steel.Cross ?? new List<PickTowerCrossSteel>()).Select(one => PickTowerCrossSteelDocument.FromDomain(one ?? new PickTowerCrossSteel())).ToList(),
        };

        internal PickTowerSteel ToDomain()
        {
            const string where = nameof(PickTowerDocument.Steel) + ".";
            return new PickTowerSteel
            {
                IsOn = IsOn ?? throw PickTowerDocument.Missing(where + nameof(IsOn)),
                Support = PickTowerDocument.Known(Support, where + nameof(Support)),
                Frame = Frame?.ToDomain(where + nameof(Frame) + "."),
                Beam = Beam?.ToDomain(where + nameof(Beam) + "."),
                Measure = PickTowerDocument.Known(Measure, where + nameof(Measure)),
                InsideWidth = InsideWidth ?? throw PickTowerDocument.Missing(where + nameof(InsideWidth)),
                Ties = Ties ?? throw PickTowerDocument.Missing(where + nameof(Ties)),
                Tie = Tie?.ToDomain(where + nameof(Tie) + "."),
                UnderTransfer = PickTowerDocument.Known(UnderTransfer, where + nameof(UnderTransfer)),
                Cross = PickTowerDocument.Each(Cross ?? throw PickTowerDocument.Missing(where + nameof(Cross)), where + nameof(Cross), (one, at) => one.ToDomain(at)),
            };
        }
    }

    /// <summary>I-79 (Lote 16): the steel of one tunnel across. Its names on disk are FROZEN.</summary>
    public sealed class PickTowerCrossSteelDocument
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public PickTowerFrameChoiceDocument Frame { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public PickTowerFrameChoiceDocument Transfer { get; set; }

        public int? Ties { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public PickTowerBeamChoiceDocument Tie { get; set; }

        public PickTowerTransferJoint? Joint { get; set; }

        public double? Drop { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public PickTowerBeamChoiceDocument Tip { get; set; }

        internal static PickTowerCrossSteelDocument FromDomain(PickTowerCrossSteel one) => new PickTowerCrossSteelDocument
        {
            Frame = PickTowerFrameChoiceDocument.FromDomain(one.Frame),
            Transfer = PickTowerFrameChoiceDocument.FromDomain(one.Transfer),
            Ties = one.Ties,
            Tie = PickTowerBeamChoiceDocument.FromDomain(one.Tie),
            Joint = one.Joint,
            Drop = one.Drop,
            Tip = PickTowerBeamChoiceDocument.FromDomain(one.Tip),
        };

        internal PickTowerCrossSteel ToDomain(string where) => new PickTowerCrossSteel
        {
            Frame = Frame?.ToDomain(where + nameof(Frame) + "."),
            Transfer = Transfer?.ToDomain(where + nameof(Transfer) + "."),
            Ties = Ties ?? throw PickTowerDocument.Missing(where + nameof(Ties)),
            Tie = Tie?.ToDomain(where + nameof(Tie) + "."),
            Joint = PickTowerDocument.Known(Joint, where + nameof(Joint)),
            Drop = Drop ?? throw PickTowerDocument.Missing(where + nameof(Drop)),
            Tip = Tip?.ToDomain(where + nameof(Tip) + "."),
        };
    }

    /// <summary>I-79 (Lote 16): a rigid frame the tower took, with the template it came from. Its names on disk are FROZEN.</summary>
    public sealed class PickTowerFrameChoiceDocument
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string TemplateId { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string TemplateName { get; set; }

        public SteelFrameContentDocument Content { get; set; }

        internal static PickTowerFrameChoiceDocument FromDomain(PickTowerFrameChoice one) => one == null ? null : new PickTowerFrameChoiceDocument
        {
            TemplateId = one.TemplateId,
            TemplateName = one.TemplateName,
            Content = SteelFrameContentDocument.FromDomain(one.Content),
        };

        internal PickTowerFrameChoice ToDomain(string where) =>
            new PickTowerFrameChoice(TemplateId, TemplateName, (Content ?? throw PickTowerDocument.Missing(where + nameof(Content))).ToDomain(where + nameof(Content) + "."));
    }

    /// <summary>I-79 (Lote 16): a beam the tower took, with the template it came from. Its names on disk are FROZEN.</summary>
    public sealed class PickTowerBeamChoiceDocument
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string TemplateId { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string TemplateName { get; set; }

        public SteelBeamContentDocument Content { get; set; }

        internal static PickTowerBeamChoiceDocument FromDomain(PickTowerBeamChoice one) => one == null ? null : new PickTowerBeamChoiceDocument
        {
            TemplateId = one.TemplateId,
            TemplateName = one.TemplateName,
            Content = SteelBeamContentDocument.FromDomain(one.Content),
        };

        internal PickTowerBeamChoice ToDomain(string where) =>
            new PickTowerBeamChoice(TemplateId, TemplateName, (Content ?? throw PickTowerDocument.Missing(where + nameof(Content))).ToDomain(where + nameof(Content) + "."));
    }
}

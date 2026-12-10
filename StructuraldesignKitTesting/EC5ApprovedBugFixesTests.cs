using System;
using System.Collections.Generic;
using Xunit;
using StructuralDesignKitLibrary.Connections.Fasteners;
using StructuralDesignKitLibrary.Connections.SteelTimberShear;
using StructuralDesignKitLibrary.Connections.TimberTimberShear;
using StructuralDesignKitLibrary.CrossSections;
using StructuralDesignKitLibrary.EC5;
using StructuralDesignKitLibrary.Materials;
using static StructuralDesignKitLibrary.EC5.EC5_Utilities;

namespace StructuraldesignKitTesting
{
    public class EC5ApprovedBugFixesTests
    {
        [Fact]
        public void Softwood_CLT_And_OSB_MaterialProperties_UseExactFloatingPointAndInPlaneShear()
        {
            var c16 = new MaterialTimberSoftwood("C16");
            var c18 = new MaterialTimberSoftwood("C18");
            Assert.Equal(500.0 * 2.0 / 3.0, c16.G0_005, 6);
            Assert.Equal(560.0 * 2.0 / 3.0, c18.G0_005, 6);

            var klh = new MaterialCLT(MaterialCLT.ProducerGrade.KLH);
            Assert.Equal(TimberType.Softwood, klh.Type);
            Assert.Equal(500.0 * 2.0 / 3.0, klh.G0_005InPlane, 6);
            Assert.Throws<NotImplementedException>(() => new MaterialCLT(MaterialCLT.ProducerGrade.StoraEnso));

            var osb = new MaterialPanelOSB("OSB3", 18);
            Assert.True(osb.G > 0);
            Assert.Equal(osb.G0meanInPlane, osb.G, 6);
        }

        [Fact]
        public void KhDensity_Kc90Limits_And_Kvol_MatchEC5()
        {
            var c24 = new MaterialTimberSoftwood("C24");
            var d30 = new MaterialTimberHardwood("D30");
            var gl24 = new MaterialTimberGlulam("GL24h");
            var denseHardwood = new MaterialTimberGeneric("D70_Custom", TimberType.Hardwood, 70, 70, 42, 0.6, 36, 12.0, 5.0, 0, 20000, 1330, 1250, 16800, 1050, 960, 800, 0.5, 0.55);

            // 2.1 Kh: solid timber with rho_k > 700 kg/m³ gets kh = 1.0 even when h < 150 mm (§3.2(3))
            Assert.Equal(1.0, EC5_Factors.Kh_Bending(denseHardwood, 100), 6);
            Assert.Equal(1.0, EC5_Factors.Kh_Tension(denseHardwood, 80, 100), 6);
            Assert.True(EC5_Factors.Kh_Bending(d30, 100) > 1.0);

            // 2.4 Kc90: glulam discrete support with l > 400mm or l1 < 2h drops kc,90 to 1.0 (§6.1.5(3)-(4))
            Assert.Equal(1.75, EC5_Factors.Kc90(gl24, supportType: 1), 4);
            Assert.Equal(1.75, EC5_Factors.Kc90(gl24, supportType: 1, l: 300, l1: 600, h: 250), 4);
            Assert.Equal(1.0, EC5_Factors.Kc90(gl24, supportType: 1, l: 450, l1: 600, h: 250), 4);
            Assert.Equal(1.0, EC5_Factors.Kc90(gl24, supportType: 0, l: 150, l1: 400, h: 250), 4);

            // 2.5 Kvol: 1.0 for solid softwood & hardwood; (0.01 / V)^0.2 <= 1.0 for glulam (§6.4.3 Eq. 6.51)
            Assert.Equal(1.0, EC5_Factors.Kvol(c24, 0.05, 0.20), 6);
            Assert.Equal(1.0, EC5_Factors.Kvol(d30, 0.05, 0.20), 6);
            Assert.Equal(Math.Pow(0.01 / 0.05, 0.2), EC5_Factors.Kvol(gl24, 0.05, 0.20), 6);
            Assert.Equal(1.0, EC5_Factors.Kvol(gl24, 0.005, 0.20), 6);
        }

        [Fact]
        public void RectangularMemberCheck_Fire_AcceptsStandardTimberAndUsesResidualSectionForKh()
        {
            var c24 = new MaterialTimberSoftwood("C24");
            // Cold h = 180mm (khy = 1.0), after 30 min 4-side charring h_res < 150mm (khy > 1.0)
            var csCold = new CrossSectionRectangular(160, 180, c24);
            List<string> fireReport;
            double fireUtil = EC5_MemberCheck.RectangularMemberCheck_Fire(
                csCold, 0.8, 1.3, 3.0, 3.0,
                fireMinutes: 30,
                sidesExposed: new List<bool> { true, true, true, true },
                Fx: 0, Fy: 0, Fz: 5.0, Mx: 0, My: 5.0, Mz: 0,
                out fireReport);

            Assert.True(fireUtil > 0);
            var residual = csCold.ComputeReducedCrossSection(30, true, true, true, true);
            double expectedResidualKhy = Math.Round(EC5_Factors.Kh_Bending(c24, residual.H), 2);
            Assert.True(expectedResidualKhy > 1.0);
            Assert.Contains(fireReport, line => line.Contains("khy=" + expectedResidualKhy));
        }

        [Fact]
        public void BaubucheCloning_FlatwiseTorsion_KShape_And_CLTGuards_WorkCorrectly()
        {
            // 1.3 BauBuche: edgewise Z-bending uses width b, and shared material instance is not mutated in place
            var sharedBb = new MaterialTimberBaubuche("GL75h_Cl1");
            double origFmyk = sharedBb.Fmyk;
            var bbBeam1 = new CrossSectionRectangular(400, 300, sharedBb);
            var bbBeam2 = new CrossSectionRectangular(400, 300, sharedBb);
            Assert.Equal(origFmyk, sharedBb.Fmyk, 6);
            var bbMat1 = (MaterialTimberBaubuche)bbBeam1.Material;
            var bbMat2 = (MaterialTimberBaubuche)bbBeam2.Material;
            Assert.Equal(bbMat1.Fmyk, bbMat2.Fmyk, 6);
            Assert.Equal(75.0 * Math.Pow(300.0 / 400.0, 0.12), bbMat1.Fmzk, 6);

            // 1.4 & 2.2 Flatwise rectangular torsion & KShape: 300x100 matches 100x300
            var c24 = new MaterialTimberSoftwood("C24");
            var upright = new CrossSectionRectangular(100, 300, c24);
            var flat = new CrossSectionRectangular(300, 100, c24);
            Assert.Equal(upright.TorsionalInertia, flat.TorsionalInertia, 6);
            Assert.Equal(upright.TorsionalModulus, flat.TorsionalModulus, 6);
            Assert.Equal(1.15, EC5_Factors.KShape(flat, c24), 6);

            // 1.5 CLT: standard symmetric layup works; asymmetric off-center 0° CoG & mixed outer 0°-0° throw guards
            var klh = new MaterialCLT(MaterialCLT.ProducerGrade.KLH);
            var layupSym = new CLT_Layup(
                new List<double> { 40, 40, 40 },
                new List<int> { 0, 90, 0 },
                new List<MaterialCLT> { klh, klh, klh });
            Assert.True(layupSym.CS_X.VChar > 0 && !double.IsInfinity(layupSym.CS_X.VChar));

            var csAsym = new CrossSectionCLT(
                new List<double> { 40, 20, 20 },
                new List<int> { 0, 90, 0 },
                new List<MaterialCLT> { klh, klh, klh });
            Assert.Throws<NotImplementedException>(() => csAsym.ComputeCapacities());
        }

        [Fact]
        public void Kcrit_LTB_KlLVL_And_StockyColumnGate_MatchEC5()
        {
            var c24 = new MaterialTimberSoftwood("C24");
            // Shallow & laterally slender C24 plank (40x100, kh > 1, Leff = 4.0m -> lambda_rel,m > 1.4 elastic regime)
            var plank = new CrossSectionRectangular(40, 100, c24);
            double khy = EC5_Factors.Kh_Bending(c24, plank.H);
            Assert.True(khy > 1.0);

            // 2.3a LoadHeightPosition: CompressionEdge (+2h) < Centroid (0) < TensionEdge (-0.5h)
            double kComp = EC5_Factors.Kcrit(c24, plank, 2.0, false, LoadHeightPosition.CompressionEdge, khy);
            double kCent = EC5_Factors.Kcrit(c24, plank, 2.0, false, LoadHeightPosition.Centroid, khy);
            double kTens = EC5_Factors.Kcrit(c24, plank, 2.0, false, LoadHeightPosition.TensionEdge, khy);
            Assert.True(kComp < kCent && kCent < kTens);

            // 2.3b & 3.2: In slender elastic LTB (Leff = 8.0m -> lambda_rel,m > 1.4), khy in Kcrit and fmy_d cancel identically
            double utilWithKh = EC5_CrossSectionCheck.LateralTorsionalBuckling(5.0, 0, 0, 8.0, 8.0, 8.0, plank, c24, 0.8, 1.3, khy: khy);
            double utilNoKh = EC5_CrossSectionCheck.LateralTorsionalBuckling(5.0, 0, 0, 8.0, 8.0, 8.0, plank, c24, 0.8, 1.3, khy: 1.0);
            Assert.Equal(utilNoKh, utilWithKh, 6);

            // 3.3 Kl_LVL m -> mm: 6m BauBuche member in tension gets kl_lvl = (3000 / 6000)^0.06 < 1.0
            var bb = new MaterialTimberBaubuche("GL75h_Cl1");
            var bbCs = new CrossSectionRectangular(120, 240, bb);
            List<string> bbReport;
            EC5_MemberCheck.RectangularMemberCheck(bbCs, 0.8, 1.25, 3.0, 3.0, 6.0, 50.0, 0, 0, 0, 0, 0, out bbReport);
            Assert.Contains(bbReport, line => line.Contains("kl_lvl=" + Math.Round(Math.Pow(3000.0 / 6000.0, 0.06), 2)));

            // 3.4 §6.3.2(2) gate: very short stocky column (200x200, leff = 0.5m -> lambda_rel < 0.3) skips §6.3.2
            var stocky = new CrossSectionRectangular(200, 200, c24);
            List<string> stockyReport;
            EC5_MemberCheck.RectangularMemberCheck(stocky, 0.8, 1.3, 0.5, 0.5, -50.0, 0, 0, 0, 5.0, 0, out stockyReport);
            Assert.DoesNotContain(stockyReport, line => line.Contains("clause 6.3.2"));
        }

        [Fact]
        public void Fasteners_OuterSteelPlates_And_BlockShear_MatchEC5()
        {
            var c24 = new MaterialTimberSoftwood("C24");
            var osb = new MaterialPanelOSB("OSB3", 18);

            // 4.1 Bolt & Dowel: Type == Bolt, Table 8.4/8.5 unloaded-end threshold at 30° (170° -> Q1 10° -> 4d)
            var bolt = new FastenerBolt(12, 400);
            Assert.Equal(FastenerType.Bolt, bolt.Type);
            bolt.ComputeSpacings(170);
            Assert.Equal(4.0 * 12.0, bolt.a3cmin, 6);
            bolt.ComputeSpacings(45);
            Assert.Equal((1.0 + 6.0 * Math.Sin(Math.PI / 4.0)) * 12.0, bolt.a3cmin, 6);

            // 4.2 Nail: Squarred_Grooved preserves 0.45 * fu * d^2.6 (Eq. 8.14), d=8mm uses nail formula, steel-timber 0.7x only on a1/a2
            var sqNail = new FastenerNail(FastenerNail.NailTypes.Squarred_Grooved, 4.0, 60, 600, false);
            Assert.Equal(0.45 * 600.0 * Math.Pow(4.0, 2.6), sqNail.MyRk, 6);
            var nail8 = new FastenerNail(FastenerNail.NailTypes.Round, 8.0, 100, 600, predrilled: true);
            nail8.ComputeEmbedmentStrength(c24, 90);
            Assert.Equal(0.082 * (1.0 - 0.01 * 8.0) * c24.RhoK, nail8.Fhk, 6);

            // 4.3 Outer steel plates: OSB thickness passed, isThinPlate/isThickPlate populated, ropeEffect=false skips withdrawal
            var shortNail = new FastenerNail(FastenerNail.NailTypes.Round, 4.0, 20, 600, false);
            var singleOuterOsb = new SingleOuterSteelPlate(shortNail, 2.0, 0, osb, 18, ropeEffect: false);
            Assert.True(singleOuterOsb.isThinPlate && !singleOuterOsb.isThickPlate);
            Assert.True(singleOuterOsb.Capacity > 0);

            var steelWoodConn = new SingleOuterSteelPlate(sqNail, 2.0, 0, c24, 50, ropeEffect: false);
            sqNail.ComputeSpacings(0, steelWoodConn);
            Assert.Equal(10.0 * 4.0 * 0.7, sqNail.a1min, 6);
            Assert.Equal(15.0 * 4.0, sqNail.a3tmin, 6); // end distance NOT multiplied by 0.7 (§8.3.1.4(1))

            // 4.4a & 4.4b Block shear: DoubleOuterSteelPlate uses 1x central timber thickness; intermediate plate interpolates cleanly
            var dblThick = new DoubleOuterSteelPlate(bolt, 12.0, 0, c24, 100, ropeEffect: false);
            Assert.True(dblThick.isThickPlate);
            double bsDbl = EC5_ConnectionCheck.BlockShearFailureCapacity(dblThick, SumLti: 80, SumLvi: 400);
            double expectedTens = 1.5 * (100.0 * 80.0) * c24.Ft0k;
            double expectedShear = 0.7 * (100.0 * 400.0) * c24.Fvk;
            Assert.Equal(Math.Max(expectedTens, expectedShear), bsDbl, 4);

            var singleThin = new SingleOuterSteelPlate(bolt, 6.0, 0, c24, 100, ropeEffect: false);
            var singleMid = new SingleOuterSteelPlate(bolt, 9.0, 0, c24, 100, ropeEffect: false);
            var singleThick = new SingleOuterSteelPlate(bolt, 12.0, 0, c24, 100, ropeEffect: false);
            double bsThin = EC5_ConnectionCheck.BlockShearFailureCapacity(singleThin, 80, 400);
            double bsMid = EC5_ConnectionCheck.BlockShearFailureCapacity(singleMid, 80, 400);
            double bsThick = EC5_ConnectionCheck.BlockShearFailureCapacity(singleThick, 80, 400);
            Assert.Equal(0.5 * (bsThin + bsThick), bsMid, 4);
        }

        [Fact]
        public void PR8ReviewFixes_BaubucheCloneOverrides_ProtrudingNailOverlap_And_ExcelOsbFhk()
        {
            // 1. BauBuche Clone() preserves caller overrides on E / Density while keeping size factors independent
            var customBb = new MaterialTimberBaubuche("GL75h_Cl1");
            customBb.E = 14000;
            customBb.Density = 900;
            var csBb = new CrossSectionRectangular(120, 300, customBb);
            Assert.Equal(14000, csBb.Material.E, 6);
            Assert.Equal(900, csBb.Material.Density, 6);
            Assert.Equal(14000 * csBb.MomentOfInertia_Y, csBb.EIy, 2);

            // 2. Protruding partially threaded nail (120mm nail, 40mm tip thread -> [80, 120]mm) in 40mm + 4mm + 40mm ([44, 84]mm)
            // Only 4mm of thread overlaps pointside timber (< 6d = 24mm), so ropeEffect=true must reject < 6d penetration
            var c24 = new MaterialTimberSoftwood("C24");
            var protrudingNail = new FastenerNail(FastenerNail.NailTypes.AnnularRing, 4.0, 120, 600, false, fax: 6.0, fHead: 15.0, threadLength: 40.0);
            Assert.Throws<Exception>(() => new SingleInnerSteelPlate(protrudingNail, 4.0, 0, c24, 40.0, ropeEffect: true));

            // 3. Excel Fhk UDF supports "OSB3" / "OSB4" tags when panel thickness is provided
            double fhkOsbExcel = StructuralDesignKitExcel.ExcelFormulae.Fhk("Bolt_D12_Fu400", 0, "OSB3", 18.0);
            Assert.Equal(50.0 * Math.Pow(12.0, -0.6) * Math.Pow(18.0, 0.2), fhkOsbExcel, 6);
        }

        [Fact]
        public void PR9ReviewFixes_SingleOuterNailPenetration_And_BaubucheStrengthOverrides()
        {
            var c24 = new MaterialTimberSoftwood("C24");

            // 1. SingleOuterSteelPlate with ropeEffect=false validates nail penetration and caps t1 to embedded length (§8.2.3(3) & §8.3.1.2)
            var tooShortSmoothNail = new FastenerNail(FastenerNail.NailTypes.Round, 4.0, 20, 600, false); // 18mm < 8d (32mm) in 50mm blind timber
            Assert.Throws<Exception>(() => new SingleOuterSteelPlate(tooShortSmoothNail, 2.0, 0, c24, 50.0, ropeEffect: false));

            var zeroPenNail = new FastenerNail(FastenerNail.NailTypes.Round, 4.0, 4, 600, false); // 0mm penetration through 4mm plate
            Assert.Throws<Exception>(() => new SingleOuterSteelPlate(zeroPenNail, 4.0, 0, c24, 50.0, ropeEffect: false));

            // 40mm smooth nail (d=4mm) through 2mm plate into 80mm timber -> 38mm >= 8d (32mm); modes a, c, d must use t1=38mm, not 80mm
            var blindSmoothNail = new FastenerNail(FastenerNail.NailTypes.Round, 4.0, 40, 600, false);
            var blindConn = new SingleOuterSteelPlate(blindSmoothNail, 2.0, 0, c24, 80.0, ropeEffect: false);
            var exact38Conn = new SingleOuterSteelPlate(blindSmoothNail, 2.0, 0, c24, 38.0, ropeEffect: false);
            Assert.Equal(exact38Conn.Capacities[0], blindConn.Capacities[0], 6); // mode a
            Assert.Equal(exact38Conn.Capacities[2], blindConn.Capacities[2], 6); // mode c
            Assert.Equal(exact38Conn.Capacities[3], blindConn.Capacities[3], 6); // mode d

            // 2. BauBuche preserves caller-overridden strengths across size-factor application and fire reduced-section cloning
            var reducedBb = new MaterialTimberBaubuche("GL75h_Cl1");
            reducedBb.Fmyk = 50.0;
            var cs600 = new CrossSectionRectangular(120, 600, reducedBb);
            Assert.Equal(50.0, ((IMaterialTimber)cs600.Material).Fmyk, 6);

            var cs300 = new CrossSectionRectangular(120, 300, reducedBb);
            Assert.Equal(50.0 * Math.Pow(600.0 / 300.0, 0.1), ((IMaterialTimber)cs300.Material).Fmyk, 6);

            var csFire = cs300.ComputeReducedCrossSection(60, true, false, true, true); // top+bottom charred by 60 * 0.70 = 42mm each -> h = 216mm
            Assert.Equal(50.0 * Math.Pow(600.0 / csFire.H, 0.1), ((IMaterialTimber)csFire.Material).Fmyk, 6);
        }
    }
}

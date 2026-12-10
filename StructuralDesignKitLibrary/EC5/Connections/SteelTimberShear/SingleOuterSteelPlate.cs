using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using StructuralDesignKitLibrary.Connections.Interface;
using StructuralDesignKitLibrary.Materials;

namespace StructuralDesignKitLibrary.Connections.SteelTimberShear
{
	public class SingleOuterSteelPlate : ISteelTimberShear
	{


		public IFastener Fastener { get; set; }
		public double SteelPlateThickness { get; set; }
		public bool isThickPlate { get; set; }
		public bool isThinPlate { get; set; }
		public double Angle { get; set; }
		public IMaterialTimber Timber { get; set; }
		public double TimberThickness { get; set; }
		public List<string> FailureModes { get; set; }
		public List<double> Capacities { get; set; }
		public string FailureMode { get; set; }
		public double Capacity { get; set; }
		public bool RopeEffect { get; set; }
		public double Kser { get; set; }
		public double Ku { get; set; }

		public SingleOuterSteelPlate(IFastener fastener, double steelPlateThickness, double angle, IMaterialTimber timber, double timberThickness, bool ropeEffect)
		{
			Fastener = fastener;
			SteelPlateThickness = steelPlateThickness;
			Angle = angle;
			Timber = timber;
			TimberThickness = timberThickness;
			RopeEffect = ropeEffect;

			//Initialize lists
			FailureModes = new List<string>();
			Capacities = new List<double>();

			ComputeFailingModes();

			//double capacityThinPlate = Math.Min(Capacities[0], Capacities[1]);
			double capacityThinPlate = Math.Min(Capacities[0], Capacities[1]); //MODES A and B
			int thinPlateFailureMode = 0;
			if (Capacities[1] < Capacities[0]) thinPlateFailureMode = 1;

			//double capacityThickPlate = Capacities.GetRange(2, 3).Min();
			double capacityThickPlate = Capacities.GetRange(2, 3).Min(); //GET MODES C-D-E
			int thickPlateFailureMode = 2 + (Capacities.GetRange(2, 3).IndexOf(capacityThickPlate));

			isThinPlate = SteelPlateThickness <= 0.5 * Fastener.Diameter;
			isThickPlate = SteelPlateThickness >= Fastener.Diameter;

			//case thin plate
			//if (SteelPlateThickness <= 0.5 * Fastener.Diameter) Capacity = capacityThinPlate;
			if (isThinPlate)
			{
				Capacity = capacityThinPlate;
				FailureMode = FailureModes[thinPlateFailureMode];
			}

			//case thick plate
			//else if (SteelPlateThickness >= Fastener.Diameter) Capacity = capacityThickPlate;
			else if (isThickPlate)
			{
				Capacity = capacityThickPlate;
				FailureMode = FailureModes[thickPlateFailureMode];
			}

			//Case interpolation between thin and thick plate
			//else Capacity = Utilities.SDKUtilities.LinearInterpolation(steelPlateThickness, 0.5 * Fastener.Diameter, capacityThinPlate, Fastener.Diameter, capacityThickPlate);
			else
			{
				Capacity = Utilities.SDKUtilities.LinearInterpolation(steelPlateThickness, 0.5 * Fastener.Diameter, capacityThinPlate, Fastener.Diameter, capacityThickPlate);
				FailureMode = "Interpolation between thin mode " + FailureModes[thinPlateFailureMode] + " and thick mode " + FailureModes[thickPlateFailureMode];
			}

			//FailureMode = FailureModes[Capacities.IndexOf(Capacities.Min())];

			ComputeStiffnesses();
		}


		public void ComputeFailingModes()
		{
			Fastener.ComputeEmbedmentStrength(Timber, Angle, TimberThickness);

			// Effective embedment thickness t1 according to EN 1995-1-1 §8.2.3(3) (smaller of member thickness or pointside penetration)
			double effectiveTimberThickness = TimberThickness;
			if (Fastener is Fasteners.FastenerNail nail)
			{
				double nailPenetration = nail.Length - SteelPlateThickness;
				if (nailPenetration <= 0)
				{
					throw new Exception("Nail length must exceed the outer steel plate thickness");
				}
				if (nailPenetration < TimberThickness)
				{
					bool isThreaded = nail.NailType == Fasteners.FastenerNail.NailTypes.AnnularRing || nail.NailType == Fasteners.FastenerNail.NailTypes.Twisted;
					double minLateralPenetration = (isThreaded ? 6.0 : 8.0) * nail.Diameter;
					if (nailPenetration < minLateralPenetration)
					{
						throw new Exception(String.Format("The nail pointside penetration length ({0}mm) should be at least {1}mm ({2}d according to EN 1995-1-1 §8.3.1.2)", nailPenetration, minLateralPenetration, isThreaded ? 6 : 8));
					}
					effectiveTimberThickness = nailPenetration;
				}
			}

			double capacity = 0;
			double RopeEffectCapacity = 0;
			if (RopeEffect)
			{
				Fastener.ComputeWithdrawalStrength(this);
				RopeEffectCapacity = Fastener.FaxRk / 4;
			}

			//Failure mode according to EN 1995-1-1 Eq (8.10)

			//thin steel plate
			//Failure mode a
			FailureModes.Add("a");
			Capacities.Add(0.4 * Fastener.Fhk * effectiveTimberThickness * Fastener.Diameter);

			//Failure mode b
			FailureModes.Add("b");
			capacity = 1.15 * Math.Sqrt(2 * Fastener.MyRk * Fastener.Fhk * Fastener.Diameter);
			if (RopeEffect) capacity += Math.Min(Fastener.MaxJohansenPart * capacity, RopeEffectCapacity);
			Capacities.Add(capacity);

			//thick steel plate
			//Failure mode 
			FailureModes.Add("c");
			Capacities.Add(Fastener.Fhk * effectiveTimberThickness * Fastener.Diameter);

			FailureModes.Add("d");
			capacity = Capacities[2] * (Math.Sqrt(2 + 4 * Fastener.MyRk / (Fastener.Fhk * Fastener.Diameter * Math.Pow(effectiveTimberThickness, 2))) - 1);
			if (RopeEffect) capacity += Math.Min(Fastener.MaxJohansenPart * capacity, RopeEffectCapacity);
			Capacities.Add(capacity);

			FailureModes.Add("e");
			capacity = 2.3 * Math.Sqrt(Fastener.MyRk * Fastener.Fhk * Fastener.Diameter);
			if (RopeEffect) capacity += Math.Min(Fastener.MaxJohansenPart * capacity, RopeEffectCapacity);
			Capacities.Add(capacity);
		}

		public void ComputeStiffnesses()
		{
			Kser = Fastener.ComputeSlipModulus(Timber.RhoMean);
			Kser *= 2; //for steel to timber connection, Kser may be multiplied by 2.0 (EN 1995-1-1 §7.1(2))

			Ku = Kser * 2 / 3;
		}
	}
}

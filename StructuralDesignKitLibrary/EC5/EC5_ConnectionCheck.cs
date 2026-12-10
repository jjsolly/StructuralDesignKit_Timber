using System;
using System.Collections.Generic;
using System.IdentityModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using StructuralDesignKitLibrary.Connections.Interface;
using StructuralDesignKitLibrary.Connections.SteelTimberShear;
using StructuralDesignKitLibrary.Materials;
using StructuralDesignKitLibrary.Utilities;

namespace StructuralDesignKitLibrary.EC5
{
	static public class EC5_ConnectionCheck
	{
		/// <summary>
		/// Determines whether the Annex A block/plug shear check is required for a connection row parallel to grain.
		/// Under UKNA §NA.3.1, Annex A is only required when a row parallel to grain has >= 10 fasteners (d <= 6mm) or >= 5 fasteners (d > 6mm).
		/// </summary>
		static public bool IsBlockShearCheckRequired(double fastenerDiameter, int fastenersInRow)
		{
			if (fastenersInRow <= 1) return false;

			if (EC5_Settings.ActiveNationalAnnex == EC5_Utilities.NationalAnnex.UK_BS)
			{
				return (fastenerDiameter <= 6.0) ? (fastenersInRow >= 10) : (fastenersInRow >= 5);
			}

			return true;
		}

		/// <summary>
		/// Computes the ULS design utilisation ratio for block/plug shear (respecting UKNA §NA.3.1 fastener-per-row exemption when fastenersInRow > 0).
		/// </summary>
		static public double BlockShearUtilisation(double Fed_N, ISteelTimberShear connection, double SumLti, double SumLvi, double kmod, double ym, int fastenersInRow = -1)
		{
			if (fastenersInRow > 0 && !IsBlockShearCheckRequired(connection.Fastener.Diameter, fastenersInRow))
			{
				return 0.0;
			}

			double fbsRk = BlockShearFailureCapacity(connection, SumLti, SumLvi);
			double fbsRd = fbsRk * kmod / ym;
			return Math.Abs(Fed_N) / fbsRd;
		}

		/// <summary>
		/// Returns the block shear and plug shear failure at multiple dowel-type steel-to-timber connections in [N]
		/// according to EN 1995-1-1:2004+A2:2014 Annex A
		/// </summary>
		/// <param name="connection"></param>
		/// <param name="SumLti"></param>
		/// <param name="SumLvi"></param>
		/// <returns></returns>
		static public double BlockShearFailureCapacity(ISteelTimberShear connection, double SumLti, double SumLvi)
		{
			string failureMode = connection.FailureMode;

			// EN 1995-1-1 §8.2.3(1)-(2): linear interpolation between thin (<= 0.5d) and thick (>= d) steel plate capacities
			if (failureMode != null && failureMode.StartsWith("Interpolation"))
			{
				if (connection is SingleOuterSteelPlate)
				{
					string thinMode = (connection.Capacities[1] < connection.Capacities[0]) ? "b" : "a";
					List<double> thickCaps = connection.Capacities.GetRange(2, 3);
					string thickMode = connection.FailureModes[2 + thickCaps.IndexOf(thickCaps.Min())];

					double capThin = ComputeBlockShearForMode(connection, thinMode, SumLti, SumLvi);
					double capThick = ComputeBlockShearForMode(connection, thickMode, SumLti, SumLvi);
					return SDKUtilities.LinearInterpolation(connection.SteelPlateThickness, 0.5 * connection.Fastener.Diameter, capThin, connection.Fastener.Diameter, capThick);
				}
				else if (connection is DoubleOuterSteelPlate)
				{
					string thinMode = (connection.Capacities[1] < connection.Capacities[0]) ? "k" : "j";
					string thickMode = (connection.Capacities[3] < connection.Capacities[2]) ? "m" : "l";

					double capThin = ComputeBlockShearForMode(connection, thinMode, SumLti, SumLvi);
					double capThick = ComputeBlockShearForMode(connection, thickMode, SumLti, SumLvi);
					return SDKUtilities.LinearInterpolation(connection.SteelPlateThickness, 0.5 * connection.Fastener.Diameter, capThin, connection.Fastener.Diameter, capThick);
				}
			}

			return ComputeBlockShearForMode(connection, failureMode, SumLti, SumLvi);
		}

		static private double ComputeBlockShearForMode(ISteelTimberShear connection, string failureMode, double SumLti, double SumLvi)
		{
			double tef = 0;
			double Anet_v;

			IMaterialTimber timber = connection.Timber;

			switch (failureMode)
			{

				case "c":
				case "f":
				case "j":
				case "l":
				case "k":
				case "m":
					tef = connection.TimberThickness;
					break;

				case "a":
					tef = 0.4 * connection.TimberThickness;
					break;

				case "b":
					tef = 1.4 * Math.Sqrt(connection.Fastener.MyRk / (connection.Fastener.Fhk * connection.Fastener.Diameter));
					break;

				case "e":
				case "h":
					tef = 2 * Math.Sqrt(connection.Fastener.MyRk / (connection.Fastener.Fhk * connection.Fastener.Diameter));
					break;

				case "d":
				case "g":
					tef = connection.TimberThickness * (Math.Sqrt(2 + 4 * connection.Fastener.MyRk / (connection.Fastener.Fhk * connection.Fastener.Diameter * Math.Pow(connection.TimberThickness, 2))) - 1);
					break;

				default:
					throw new Exception("Failure mode not considered for BlockShearFailureCapacity");
			}

			Anet_v = ComputeAnet_v(failureMode, tef, SumLvi, SumLti);

			double Anet_t = ComputeAnet_t(failureMode, connection.TimberThickness, SumLti);

			double tensileStrength = 1.5 * Anet_t * timber.Ft0k;
			double shearStrength = 0.7 * Anet_v * timber.Fvk;


			return Math.Max(tensileStrength, shearStrength);


		}

		static private double ComputeAnet_t(string failureMode, double t, double sumLnetT)
		{
			switch (failureMode)
			{

				case "a":
				case "b":
				case "c":
				case "d":
				case "e":
				case "j":
				case "l":
				case "k":
				case "m":
					return t * sumLnetT;
				case "f":
				case "g":
				case "h":
					return t * sumLnetT * 2;
				default: throw new Exception("Failure mode not considered for BlockShearFailureCapacity");
			}



		}

		static private double ComputeAnet_v(string failureMode, double tef, double sumLnetV, double sumLnetT)
		{
			switch (failureMode)
			{
				// Full-thickness block shear on 1 timber member (SingleOuterSteelPlate mode c; DoubleOuterSteelPlate central timber modes j, l, k, m)
				case "c":
				case "j":
				case "l":
				case "k":
				case "m":
					return tef * sumLnetV;

				// Full-thickness block shear on 2 outer timber members (SingleInnerSteelPlate mode f)
				case "f":
					return tef * sumLnetV * 2;

				// Plug shear on 1 timber member (EN 1995-1-1 Eq. A.3)
				case "a":
				case "b":
				case "d":
				case "e":
					return sumLnetV / 2 * (sumLnetT + 2 * tef);

				// Plug shear on 2 outer timber members (SingleInnerSteelPlate modes g, h)
				case "h":
				case "g":
					return sumLnetV / 2 * (sumLnetT + 2 * tef) * 2;


				default: throw new Exception("Failure mode not considered for BlockShearFailureCapacity");
			}



		}


	}
}

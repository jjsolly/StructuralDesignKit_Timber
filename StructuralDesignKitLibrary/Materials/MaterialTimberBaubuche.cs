using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using StructuralDesignKitLibrary.EC5;
using static StructuralDesignKitLibrary.EC5.EC5_Utilities;
using static StructuralDesignKitLibrary.Materials.MaterialCLT;

namespace StructuralDesignKitLibrary.Materials
{
    public class MaterialTimberBaubuche : IMaterial, IMaterialTimber
    {

        #region Object properties

        public string Grade { get; set; }

        public double Density { get; set; }

        public double E { get; set; }

        public double G { get; set; }

        public TimberType Type { get { return type; } }

        private double _fmyk;
        private double _baseFmyk;
        private double _fmzk;
        private double _baseFmzk;
        private double _ft0k;
        private double _baseFt0k;
        private double _fc0k;
        private double _baseFc0k;
        private double _fvk;
        private double _baseFvk;

        public double Fmyk
        {
            get { return _fmyk; }
            set { _fmyk = value; _baseFmyk = value; }
        }

        public double Fmzk
        {
            get { return _fmzk; }
            set { _fmzk = value; _baseFmzk = value; }
        }

        public double Ft0k
        {
            get { return _ft0k; }
            set { _ft0k = value; _baseFt0k = value; }
        }

        public double Ft90k { get; set; }

        public double Fc0k
        {
            get { return _fc0k; }
            set { _fc0k = value; _baseFc0k = value; }
        }

        public double Fc90k { get; set; }

        public double Fvk
        {
            get { return _fvk; }
            set { _fvk = value; _baseFvk = value; }
        }

        public double Frk { get; set; }

        public double E0mean { get; set; }

        public double E90mean { get; set; }

        public double G0mean { get; set; }

        public double E0_005 { get; set; }

        public double G0_005 { get; set; }

        public double RhoMean { get; set; }

        public double RhoK { get; set; }

        public double B0 { get; set; }

        public double Bn { get; set; }
        #endregion

        #region constructor
        public MaterialTimberBaubuche(string name)
        {
            if (Enum.GetNames(typeof(MaterialTimberBaubuche.Grades)).Contains(name))
            {
                Grade = name; //Define name

                //get the Enum based on the string
                Grades grade;
                Grades.TryParse(Grade, out grade);

                //define properties
                DefineProperties(grade);

            }
            else throw new ArgumentException(String.Format("The grade {0} is not present in the database, please look at the documentation", name));


        }

        public MaterialTimberBaubuche(Grades name)
        {
            DefineProperties(name);
        }

        /// <summary>
        /// Creates an independent shallow copy preserving any caller-modified non-size properties (e.g. E, Density, B0, Bn).
        /// </summary>
        public MaterialTimberBaubuche Clone()
        {
            return (MaterialTimberBaubuche)this.MemberwiseClone();
        }

        private void DefineProperties(Grades name)
        {
            Grade = name.ToString();
            Fmyk = MaterialTimberBaubuche.fmyk[Grade];
            Fmzk = MaterialTimberBaubuche.fmzk[Grade];
            Ft0k = MaterialTimberBaubuche.ft0k[Grade];
            Ft90k = MaterialTimberBaubuche.ft90k[Grade];
            Fc0k = MaterialTimberBaubuche.fc0k[Grade];
            Fc90k = MaterialTimberBaubuche.fc90k[Grade];
            Fvk = MaterialTimberBaubuche.fvk[Grade];
            Frk = MaterialTimberBaubuche.frk[Grade];
            E0mean = MaterialTimberBaubuche.e0mean[Grade];
            E90mean = MaterialTimberBaubuche.e90mean[Grade];
            G0mean = MaterialTimberBaubuche.gmean[Grade];
            E0_005 = MaterialTimberBaubuche.e0_005[Grade];
            G0_005 = MaterialTimberBaubuche.g0_005[Grade];
            RhoMean = MaterialTimberBaubuche.rhoMean[Grade];
            RhoK = MaterialTimberBaubuche.rhoK[Grade];
            B0 = MaterialTimberBaubuche.b0;
            Bn = MaterialTimberBaubuche.bn;

            //according to design guide, density for load calculation 850Kg/m³
            Density = 850;
            E = E0mean;
            G = G0mean;
        }


        #endregion

        #region Material properties

        public static TimberType type = TimberType.Baubuche;

        //Material properties of Baubuche GL75h according to ETA-14/0354 of 11.07.2018
        public enum Grades
        {
            GL75h_Cl1,
            GL75h_Cl2,
        };

        public static readonly Dictionary<string, double> fmyk = new Dictionary<string, double>

        {
            //Baubuche
            {"GL75h_Cl1", 75},
            {"GL75h_Cl2", 75},

        };

        public static readonly Dictionary<string, double> fmzk = new Dictionary<string, double>

        {
            //Baubuche
            {"GL75h_Cl1", 75},
            {"GL75h_Cl2", 75},

        };

        public static readonly Dictionary<string, double> ft0k = new Dictionary<string, double>
        {
            //Baubuche
            {"GL75h_Cl1", 60},
            {"GL75h_Cl2", 60},
        };

        public static readonly Dictionary<string, double> ft90k = new Dictionary<string, double>
        {
            //Baubuche
            {"GL75h_Cl1", 0.6},
            {"GL75h_Cl2", 0.6},

        };

        public static readonly Dictionary<string, double> fc0k = new Dictionary<string, double>
        {
            //Baubuche
            {"GL75h_Cl1", 59.4},
            {"GL75h_Cl2", 49.5},

        };

        public static readonly Dictionary<string, double> fc90k = new Dictionary<string, double>
        {
            //Baubuche
            {"GL75h_Cl1", 14.8},
            {"GL75h_Cl2", 12.3},


        };

        public static readonly Dictionary<string, double> fvk = new Dictionary<string, double>
        {
            //Baubuche
            {"GL75h_Cl1", 4.5},
            {"GL75h_Cl2", 4.5},


        };

        public static readonly Dictionary<string, double> frk = new Dictionary<string, double>
        {
            //Baubuche
            {"GL75h_Cl1", 0},
            {"GL75h_Cl2", 0},


        };

        public static readonly Dictionary<string, double> e0mean = new Dictionary<string, double>
        {
            //Baubuche
            {"GL75h_Cl1", 16800},
            {"GL75h_Cl2", 16800},


        };

        public static readonly Dictionary<string, double> e90mean = new Dictionary<string, double>
        {
         //Baubuche
            {"GL75h_Cl1", 470},
            {"GL75h_Cl2", 470},


        };

        public static readonly Dictionary<string, double> gmean = new Dictionary<string, double>
        {
            //Baubuche
            {"GL75h_Cl1", 850},
            {"GL75h_Cl2", 850},

        };

        public static readonly Dictionary<string, double> e0_005 = new Dictionary<string, double>
        {

            //Baubuche
            {"GL75h_Cl1", 15300},
            {"GL75h_Cl2", 15300},

        };

        public static readonly Dictionary<string, double> g0_005 = new Dictionary<string, double>
        {
            //Baubuche
            {"GL75h_Cl1", 760},
            {"GL75h_Cl2", 760},

        };

        public static readonly Dictionary<string, double> rhoMean = new Dictionary<string, double>
        {
            //Baubuche
            {"GL75h_Cl1", 800},
            {"GL75h_Cl2", 800},


        };

        public static readonly Dictionary<string, double> rhoK = new Dictionary<string, double>
        {
            //Baubuche
            {"GL75h_Cl1", 730},
            {"GL75h_Cl2", 730},


        };


        public static readonly double b0 = 0.65; //according to ETA 14-0354
        public static readonly double bn = 0.70; //according to ETA 14-0354



        #endregion


        /// <summary>
        /// Update the material properties based on the size modification factors in the 
        /// ETA-14/0354 of 20.09.2021 and in Manual for design and structural calculation in accordance with Eurocode 5 - 3rd revised edition
        /// from Hans Joachim Blass, Johannes Streib
        /// </summary>
        /// <param name="b">beam width</param>
        /// <param name="h">beam height - represents the Z axis of the beam, where lamellas are stacked</param>
        [Description("Update the material properties based on the size modification factor")]
        public void UpdateBaubucheProperties(int b, int h)
        {
            // Scale from caller-preserved unscaled baselines (_base*) without mutating _base*,
            // keeping repeated calls (e.g. Clone() / fire ComputeReducedCrossSection) idempotent
            double fmykCap = (_baseFmyk == MaterialTimberBaubuche.fmyk[Grade]) ? 91.7 : _baseFmyk * (91.7 / MaterialTimberBaubuche.fmyk[Grade]);
            double ft0kCap = (_baseFt0k == MaterialTimberBaubuche.ft0k[Grade]) ? 73.0 : _baseFt0k * (73.0 / MaterialTimberBaubuche.ft0k[Grade]);
            double fvkCap = (_baseFvk == MaterialTimberBaubuche.fvk[Grade]) ? 5.8 : _baseFvk * (5.8 / MaterialTimberBaubuche.fvk[Grade]);

            //Update bending strength flatwise (Y axis):
            _fmyk = Math.Min(_baseFmyk * Math.Pow((600 / (double)h), 0.1), fmykCap); //equation d) from page 11 of the guide. Limit of 91.7 from page 11 table allowable range 

            //Update bending strength edgewise (Z axis) according to design guide P.11:
            _fmzk = _baseFmzk;
            if (b > 300) _fmzk *= Math.Pow(300 / (double)b, 0.12);
            if (b > 1200) throw new Exception("Baubuche Block gluing is limited to 1200mm according to ETA-14/0354");

            //Update tension strength:
            _ft0k = Math.Min(_baseFt0k * Math.Pow(600 / Math.Max((double)h, (double)b), 0.1), ft0kCap);

            //Update compression parallel to the grain strength:
            _fc0k = _baseFc0k;
            var kc = Math.Min(1.18, 0.0009 * (double)h + 0.892);
            if (h > 120) _fc0k *= kc;

            //Update shear strength:
            var kvh = Math.Pow(600 / (double)h, 0.13);
            _fvk = Math.Min(_baseFvk * kvh, fvkCap);
        }
    }
}

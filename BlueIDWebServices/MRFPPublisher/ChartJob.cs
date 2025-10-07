using BlueIDWebServices.Code;
using System;
using System.Collections;
using System.IO;
using System.Text;

namespace BlueIDWebServices.MRFPPublisher
{
    public class ChartJob : RunnableJob
    {
        private string _templateCode;

        #region Private Properties

        //private string PdfFileName { get { return _outputPath + "chart/output/" + GetProperty(Code.Constants.CHART_BASE_NAME) + ".pdf"; } }
        //private string LogFileName { get { return _outputPath + "chart/exstream/" + GetProperty(Code.Constants.CHART_BASE_NAME) + ".log"; } }
        //private string DataFileName { get { return _outputPath + "chart/input/" + GetProperty(Code.Constants.CHART_BASE_NAME); } }
        //private string TifFileName { get { return _outputPath + "chart/output/" + GetProperty(Code.Constants.CHART_BASE_NAME) + ".tif"; } }
        //private string PngFileName { get { return _outputPath + "chart/output/" + GetProperty(Code.Constants.CHART_BASE_NAME) + ".png"; } }
        //private string TraceFileName { get { return _outputPath + "chart/trace/" + GetProperty(Code.Constants.CHART_BASE_NAME) + ".txt"; } }

        private string PdfFileName { get { return Path.Combine(_outputPath, "chart","output", GetProperty(Code.Constants.CHART_BASE_NAME)+".pdf"); } }
        private string LogFileName { get { return Path.Combine(_outputPath, "chart","exstream", GetProperty(Code.Constants.CHART_BASE_NAME) + ".log"); } }
        private string DataFileName { get { return Path.Combine(_outputPath, "chart","input", GetProperty(Code.Constants.CHART_BASE_NAME)); } }
        private string TifFileName { get { return Path.Combine(_outputPath, "chart","output", GetProperty(Code.Constants.CHART_BASE_NAME) + ".tif"); } }
        private string PngFileName { get { return Path.Combine(_outputPath, "chart","output", GetProperty(Code.Constants.CHART_BASE_NAME) + ".png"); } }
        private string TraceFileName { get { return Path.Combine(_outputPath, "chart","trace", GetProperty(Code.Constants.CHART_BASE_NAME) + ".txt"); } }

        #endregion

        #region Constructor

        public ChartJob(ref ArrayList logmsgs, string outputPath, string envPath, string cachePath, string templateCode) :
            base(ref logmsgs, outputPath, envPath, cachePath)
        {
            _templateCode = templateCode;
        }

        #endregion

        #region Overrides

        public override string GetJobType()
        {
            return "CreateDocument.Chart";
        }

        public override void WriteInputs()
        {
            CreateDirectories();
            WriteChartData();
            WriteTrace();
        }

        #endregion

        #region Public Properties

        public TemplateDocumentChart ChartTemplate { get; set; }

        #endregion

        #region Public Methods

        public string[] GetColumnsForGraphsInput()
        {
            if (AppConfig.PngChartEnabled)
                return ChartTemplate.GetColumnsForGraphsInput(PngFileName);
            else
                return ChartTemplate.GetColumnsForGraphsInput(TifFileName);
            //
        }

        public string ExstreamArgs()
        {
            // Case 11508 (Miles): Adding ability to look for a specific chart file by template code
            string controlFile = Utilities.GetExstreamControlFilePath("chart", _templateCode, _envPath);
            Log(Code.Constants.DEBUG_JOB, "Using template control file: " + controlFile);

            string controlArg = "-controlfile=" + _envPath + controlFile;
            string templateFileName = ChartTemplate.GetChartTemplate();
            string filemapArg = "-filemap=CHARTDRIVER," + templateFileName + " -filemap=CHARTDATA," + DataFileName;
            string outputArg = "-filemap=OUTPUTCHART," + PdfFileName;
            string msgArg = "-messagefile=" + LogFileName;

            TrackFileOnDisk(PdfFileName, Code.Constants.FILE_CATEGORY_OUTPUT);
            TrackFileOnDisk(LogFileName, Code.Constants.FILE_CATEGORY_EXSTREAM);

            string addparam = ReadAdditionalParamsFromFile(_envPath, controlFile);
            return controlArg + " " + (addparam.Length > 0 ? addparam + " " : String.Empty) + filemapArg + " " + outputArg + " " + msgArg;
        }

        public string GhostscriptArgs()
        {
            if (AppConfig.PngChartEnabled)
                return GhostscriptPngArgs();
            else
                return GhostscriptTifArgs();
            //
        }

        public string NConvertArgs()
        {
            if (AppConfig.PngChartEnabled)
                return NConvertPngArgs();
            else
                return NConvertTifArgs();
            //
        }

        public string CompressorArgs()
        {
            string pdfFileName = PdfFileName;
            return pdfFileName + " " + pdfFileName;
        }

        #endregion

        #region Private Methods

        private void CreateDirectories()
        {
            //Code.Utilities.CreateDirectory(_outputPath + "chart");
            //Code.Utilities.CreateDirectory(_outputPath + "chart/input");
            //Code.Utilities.CreateDirectory(_outputPath + "chart/output");
            //Code.Utilities.CreateDirectory(_outputPath + "chart/exstream");
            //Code.Utilities.CreateDirectory(_outputPath + "chart/trace");


            Code.Utilities.CreateDirectory(Path.Combine(_outputPath, "chart"));
            Code.Utilities.CreateDirectory(Path.Combine(_outputPath, "chart", "input"));
            Code.Utilities.CreateDirectory(Path.Combine(_outputPath, "chart", "output"));
            Code.Utilities.CreateDirectory(Path.Combine(_outputPath, "chart", "exstream")); 
            Code.Utilities.CreateDirectory(Path.Combine(_outputPath, "chart", "trace"));

        }

        private void WriteChartData()
        {
            string outputFileName = DataFileName;
            TrackFileOnDisk(outputFileName, Code.Constants.FILE_CATEGORY_INPUT);
            ChartTemplate.WriteChartData(outputFileName);
        }

        private void WriteTrace()
        {
            string outputFileName = TraceFileName;
            TrackFileOnDisk(outputFileName, Code.Constants.FILE_CATEGORY_TRACE);
            try
            {
                Encoding encoding = Encoding.GetEncoding(1252);
                using (StreamWriter FileStr = new StreamWriter(outputFileName, false, encoding))
                {
                    FileStr.Write("%EXSTREAMEXE% " + ExstreamArgs() + Environment.NewLine);
                    FileStr.Write("%GSEXE% " + GhostscriptArgs() + Environment.NewLine);
                    FileStr.Write("%NCONVERTEXE% " + NConvertArgs() + Environment.NewLine);
                    FileStr.Write("pause" + Environment.NewLine);
                }
            }
            catch (Exception ex)
            {
                Log(Code.Constants.SEVERE_JOB, "WriteTrace Exception: " + ex.ToString());
            }
        }

        private string GhostscriptTifArgs()
        {
            return GhostscriptArgs("tiff32nc", TifFileName);
        }

        private string GhostscriptPngArgs()
        {
            return GhostscriptArgs("pngalpha", PngFileName);
        }

        private string GhostscriptArgs(string deviceType, string fileName)
        {
            TrackFileOnDisk(fileName, Code.Constants.FILE_CATEGORY_OUTPUT);
            string actualFileName = fileName;

            string standardArg = String.Format("-dSAFER -dBATCH -dNOPAUSE -sDEVICE={0} -dTextAlphaBits=4 -dMaxStripSize=0 -sCompression=none -r300", deviceType);

            if (actualFileName.Contains(" "))
            {
                StringBuilder sb = new StringBuilder(300);
                int n = Utilities.GetShortPathName(actualFileName, sb, 300);
                if (n != 0)
                    actualFileName = sb.ToString();
                else
                    Log(Code.Constants.SEVERE_JOB, "Unable to convert file to short file name: " + fileName);
                //
            }

            return standardArg + " -sOutputFile=" + actualFileName + " " + PdfFileName;
        }

        private string NConvertPngArgs()
        {
            string[] templateColumns = File.ReadAllText(ChartTemplate.GetChartTemplate()).Split(new string[1] { "\t" }, StringSplitOptions.None);

            string cropArg = String.Empty;
            if (templateColumns.Length > 4)
                cropArg = templateColumns[4];
            //

            if (cropArg.Contains("<RpnCalc>"))
            {
                Log("Chart-RpnCalc", "IN : " + cropArg + "  [n=" + ChartTemplate.GetN().ToString() + ", nOld=" + ChartTemplate.GetNOld().ToString() + ", nNew=" + ChartTemplate.GetNNew().ToString() + "]");
                cropArg = new RpnCalc().Evaluate(cropArg, ChartTemplate.GetN(), ChartTemplate.GetNOld(), ChartTemplate.GetNNew());
                Log("Chart-RpnCalc", "OUT: " + cropArg);
            }

            return "-out png -c 0 -keepcspace " + cropArg + " " + PngFileName;
        }

        private string NConvertTifArgs()
        {
            string filePath = ChartTemplate.GetChartTemplate();
            string cropArg = String.Empty;

            if (!String.IsNullOrEmpty(filePath))
            {
                string[] templateColumns = File.ReadAllText(filePath).Split(new string[1] { "\t" }, StringSplitOptions.None);
                if (templateColumns.Length > 4)
                    cropArg = templateColumns[4];
                //

                if (cropArg.Contains("<RpnCalc>"))
                {
                    Log("Chart-RpnCalc", "IN : " + cropArg + "  [n=" + ChartTemplate.GetN().ToString() + ", nOld=" + ChartTemplate.GetNOld().ToString() + ", nNew=" + ChartTemplate.GetNNew().ToString() + "]");
                    cropArg = new RpnCalc().Evaluate(cropArg, ChartTemplate.GetN(), ChartTemplate.GetNOld(), ChartTemplate.GetNNew());
                    Log("Chart-RpnCalc", "OUT: " + cropArg);
                }
            }

            return "-out tiff -one_strip -c 0 -keepcspace " + cropArg + " " + TifFileName;
        }

        #endregion
    }
}
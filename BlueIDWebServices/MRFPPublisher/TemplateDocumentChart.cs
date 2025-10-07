using System;
using System.Collections;
using System.IO;
using System.Text;

namespace BlueIDWebServices.MRFPPublisher
{
    public class TemplateDocumentChart : TemplateDocument
    {
        #region Private Members

        private ArrayList _firstInputData;
        private ArrayList _lastInputData;

        private string _docmapID;
        private string _requestID;
        private string _headerText;
        private string _footerText;
        private string _firstAsOfDate;
        private string _lastAsOfDate;

        private int _addcount = 0;
        private int _firstXNum;
        private int _firstYLT0;
        private int _lastXNum;
        private int _lastYLT0;

        #endregion

        #region Constructor

        public TemplateDocumentChart(ref ArrayList logmsgs, string outputPath, string envPath, string docmapID) 
            : base(ref logmsgs, outputPath, envPath)
        {
            _docmapID = docmapID;
        }

        #endregion

        #region Public Methods

        public void Initialize(string requestID, string headerText, string footerText)
        {
            // Pass me specific items in this call. Justify why you need them in here.

            // Request id is needed for chart filename
            _requestID = requestID;
            // Header text for M15 and M32 (M15xxxh)
            _headerText = headerText;
            // Footer text for M15 and M32 (M15xxxf)
            _footerText = footerText;
        }

        public void AddGraph(ref ArrayList inputData, int xNum, int yLT0, string asOfDate)
        {
            _addcount++;
            if (_addcount == 1)
            {
                // First time adding. Add to first fields.
                _firstInputData = inputData;
                _firstXNum = xNum;
                _firstYLT0 = yLT0;
                _firstAsOfDate = asOfDate;
            }
            else
            {
                // All other adds get stored into the last fields.

                // Do some loggging of this fact.
                if (_addcount > 2)
                    Log(Code.Constants.DEBUG_TEMPLATE, "AddGraph. Addcount=" + _addcount.ToString() + ". Replacing " + _lastAsOfDate + " with " + asOfDate);
                //

                _lastInputData = inputData;
                _lastXNum = xNum;
                _lastYLT0 = yLT0;
                _lastAsOfDate = asOfDate;
            }
        }

        public string GetChartTemplate()
        {
            string blackline = _addcount < 2 ? String.Empty : "Blackline";
            string suffix = String.Empty;

            if (_docmapID.StartsWith("FF22b"))
                suffix = "-FF22b";
            else if (_docmapID.StartsWith("FF17"))
                suffix = "-FF17";
            else if (_docmapID.StartsWith("FF40"))
                suffix = "-FF40";
            else if (_docmapID.StartsWith("IM1a"))
                suffix = "-IM1a";
            else if (_docmapID.StartsWith("IM2a"))
                suffix = "-IM2a";
            else if (_docmapID.StartsWith("YY1"))
                suffix = "-YY1";
            //

            return FindTemplate("chart-template", blackline + suffix + ".txt");
        }

        public void WriteChartData(string outputFileName)
        {
            try
            {
                Log(Code.Constants.DEBUG_TEMPLATE, "In TemplateDocumentChart. WriteChartData for " + outputFileName);

                using (StreamWriter sw = new StreamWriter(outputFileName, false, Encoding.GetEncoding(1252)))
                {
                    sw.WriteLine("Layout" + Code.Constants.TAB + "Language" + Code.Constants.TAB + "DocmapID" + Code.Constants.TAB + "Content");

                    if ((_firstInputData != null))
                    {
                        string col5 = _addcount < 2 ? String.Empty : "old";
                        foreach (string line in _firstInputData)
                            sw.WriteLine(line + Code.Constants.TAB + col5);
                        //
                    }

                    if ((_lastInputData != null))
                    {
                        string col5 = _addcount < 2 ? String.Empty : "new";
                        foreach (string line in _lastInputData)
                            sw.WriteLine(line + Code.Constants.TAB + col5);
                        //
                    }
                }
            }
            catch (Exception ex)
            {
                Log(Code.Constants.SEVERE_TEMPLATE, "WriteChartData exception. " + ex.ToString());
            }
        }

        public string[] GetColumnsForGraphsInput(string imageFileName)
        {
            // This function gets the entry for the GRAPHS input (part of document job)
            // ie: "docmapID" + vbTab + "tifFile" + vbTab + "textAbove" + vbTab + "textBelow" + vbTab + "xNum" + vbTab + "yLT0" + vbNewLine

            string hID = String.Empty;
            string xNum = String.Empty;
            string yLT0 = String.Empty;

            // Populate a hID when needed.
            if (_docmapID.StartsWith("MFF2"))
                hID = "MFF2";
            if (_docmapID.StartsWith("M15"))
                hID = "M15";
            else if (_docmapID.StartsWith("M32"))
                hID = "M32";
            else if (_docmapID.StartsWith("FF22b"))
                hID = "FF22b";
            else if (_docmapID.StartsWith("FF17"))
                hID = "FF17";
            else if (_docmapID.StartsWith("FF40"))
                hID = "FF40";
            else if (_docmapID.StartsWith("IM1a"))
                hID = "IM1a";
            else if (_docmapID.StartsWith("IM2a"))
                hID = "IM2a";
            else if (_docmapID.StartsWith("YY1"))
                hID = "YY1";
            else if (_docmapID.StartsWith("E22b"))  //2017-08-15: Added to map new doc map IDs
                hID = "E22b";
            else if (_docmapID.StartsWith("E17"))   //2017-08-15: Added to map new doc map IDs
                hID = "E17";
            else if (_docmapID.StartsWith("E40"))   //2017-08-15: Added to map new doc map IDs
                hID = "E40";
            //

            // Determine the xNum and yLTO, based on blackline or not.
            if ((_addcount == 1))
            {
                // single graph.
                xNum = _firstXNum.ToString();
                yLT0 = _firstYLT0.ToString();
            }
            else
            {
                // When blackline, create the <del> and <ins> tags if the first and last values are different.
                xNum = _firstXNum.Equals(_lastXNum) ? _firstXNum.ToString() : ("<del>" + _firstXNum.ToString() + "</del><ins>" + _lastXNum.ToString() + "</ins>");
                yLT0 = _firstYLT0.Equals(_lastYLT0) ? _firstYLT0.ToString() : ("<del>" + _firstYLT0.ToString() + "</del><ins>" + _lastYLT0.ToString() + "</ins>");
            }

            // Return in an array. (6 positions means delcare with number 5)
            string[] columns = new string[6];
            columns[0] = hID;
            columns[1] = imageFileName;
            columns[2] = _headerText;
            columns[3] = _footerText;
            columns[4] = xNum;
            columns[5] = yLT0;

            return columns;
        }

        public void WriteGraphs(string outputFileName)
        {
            try
            {
                string hID = String.Empty;
                string xNum = String.Empty;
                string yLT0 = String.Empty;

                // Populate a hID when needed.
                if (_docmapID.StartsWith("MFF2"))
                    hID = "MFF2";
                if (_docmapID.StartsWith("M15"))
                    hID = "M15";
                else if (_docmapID.StartsWith("M32"))
                    hID = "M32";
                else if (_docmapID.StartsWith("FF22b"))
                    hID = "FF22b";
                else if (_docmapID.StartsWith("FF17"))
                    hID = "FF17";
                else if (_docmapID.StartsWith("FF40"))
                    hID = "FF40";
                else if (_docmapID.StartsWith("IM1a"))
                    hID = "IM1a";
                else if (_docmapID.StartsWith("IM2a"))
                    hID = "IM2a";
                else if (_docmapID.StartsWith("YY1"))
                    hID = "YY1";
                else if (_docmapID.StartsWith("E22b"))
                    hID = "E22b";
                else if (_docmapID.StartsWith("E17"))
                    hID = "E17";
                else if (_docmapID.StartsWith("E40"))
                    hID = "E40";
                //

                // Determine the xNum and yLTO, based on blackline or not.
                if ((_addcount == 1))
                {
                    // single graph.
                    xNum = _firstXNum.ToString();
                    yLT0 = _firstYLT0.ToString();
                }
                else
                {
                    xNum = _firstXNum.Equals(_lastXNum) ? _firstXNum.ToString() : ("<del>" + _firstXNum + "</del><ins>" + _lastXNum + "</ins>").ToString();
                    yLT0 = _firstYLT0.Equals(_lastYLT0) ? _firstYLT0.ToString() : ("<del>" + _firstYLT0 + "</del><ins>" + _lastYLT0 + "</ins>").ToString();
                }

                string chartFileName = _layout + "." + _templateCode + "." + _masterFundCode + "." + _language + "." + _requestID + "." + _docmapID.Replace(" ", "_") + ".tif";

                using (StreamWriter sw = new StreamWriter(outputFileName, true, Encoding.GetEncoding(1252)))
                    sw.Write(hID + Code.Constants.TAB + _outputPath + "doc/chart/" + chartFileName + Code.Constants.TAB + _headerText + Code.Constants.TAB + _footerText + Code.Constants.TAB + xNum + Code.Constants.TAB + yLT0 + Environment.NewLine);
                //
            }
            catch
            {
            }
        }

        public int GetN()
        {
            if (_addcount == 1)
                return _firstXNum;
            else
                return _firstXNum + _lastXNum;
            //
        }

        public int GetNOld()
        {
            return _firstXNum;
        }

        public int GetNNew()
        {
            if (_addcount == 1)
                return 0;
            else
                return _lastXNum;
            //
        }

        #endregion
    }
}
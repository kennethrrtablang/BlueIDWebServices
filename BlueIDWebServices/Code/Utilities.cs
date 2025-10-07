using System;
using System.IO;
using System.Collections;
using System.Xml;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Configuration;


namespace BlueIDWebServices.Code
{
    public static class Utilities
    {

        public static int RetAsciiCode(Char c)
        {
            return RetAsciiCode(c.ToString());
        }

        public static int RetAsciiCode(string s)
        {
            return Microsoft.VisualBasic.Strings.Asc(s);
        }

        public static string RetAsciiChar(int AsciiCode)
        {
            return AsciiCode.ToString();
        }

        public static void CreateDirectory(string dir)
        {
            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);
            //
        }

        public static string GetPossibleMissingValue(Hashtable t, string key)
        {
            if (t[key] != null)
                return t[key].ToString();
            else
                return null;
            //
        }

        public static string[] SplitOnSpace(string s)
        {
            return s.Split(new char[1] { ' ' });
        }

        public static string GetNullableAttributeNamedItemValue(XmlNode n, string itemName, string ifNullableReturnValue = "")
        {
            XmlNode x = n.Attributes.GetNamedItem(itemName);
            if (x == null)
                return ifNullableReturnValue;
            else
                return x.Value;
            //
        }

        //Added isInRemoteServer since some exes are in bin folder, but ProdEngine.exe and pdfcompressor.exe are in remote server
        public static string RunProcess(string executable, string arguments, int wait, bool isInRemoteServer)
        {
            //StreamWriter w1 = File.AppendText(Path.Combine(System.Web.Hosting.HostingEnvironment.ApplicationPhysicalPath, "jleeLog.txt"));
            //w1.WriteLine("Before call invoke command : " + DateTime.Now.ToString("hh:mm:ss.fff"));
            //w1.Close();



            if (!File.Exists(executable))
                return "Executable doesn't exist: " + executable;
            //

            System.Diagnostics.Process p = new System.Diagnostics.Process();
            p.StartInfo.FileName = executable;
            p.StartInfo.CreateNoWindow = true;
            p.StartInfo.RedirectStandardError = true;
            p.StartInfo.RedirectStandardInput = true;
            p.StartInfo.RedirectStandardOutput = true;
            p.StartInfo.UseShellExecute = false;
            p.StartInfo.Arguments = arguments;

            long startTicks = DateTime.Now.Ticks;
            p.Start();
            string programOutput = p.StandardOutput.ReadToEnd();
            string message = String.Empty;

            if (p.WaitForExit(wait))
                message = "Success: " + (new TimeSpan(DateTime.Now.Ticks - startTicks)).TotalMilliseconds.ToString() + "ms";
            else
                message = "Timeout: Process killed.";
            //

            if (!String.IsNullOrEmpty(programOutput))
                message += Environment.NewLine + programOutput;
            //

            p.Dispose();

            return message;


            //string message = String.Empty;

            //Process p = new Process();

            //p.StartInfo.CreateNoWindow = true;
            //p.StartInfo.UseShellExecute = false;
            //p.StartInfo.RedirectStandardOutput = true;
            //p.StartInfo.RedirectStandardError = true;
            //p.StartInfo.RedirectStandardInput = true;

            //p.StartInfo.FileName = executable;
            //p.StartInfo.Arguments = arguments;

            //p.Start();

            //string output = p.StandardOutput.ReadToEnd();
            //string errormessage = p.StandardError.ReadToEnd();

            //if (p.WaitForExit(wait))
            //    message = "Success: " + (new TimeSpan(DateTime.Now.Ticks - DateTime.Now.Ticks)).TotalMilliseconds.ToString() + "ms";
            //else
            //    message = "Timeout: Process killed.";


            //p.WaitForExit();
            //p.Dispose();

            ////w1 = File.AppendText(Path.Combine(System.Web.Hosting.HostingEnvironment.ApplicationPhysicalPath, "jleeLog.txt"));
            ////w1.WriteLine("invoke command is complete: " + DateTime.Now.ToString("hh:mm:ss.fff"));
            ////w1.Close();


            //return message;


        }


        public static void CompressPDF(string inputFile, string outputFile)
        {

            if (File.Exists(inputFile))
            {
                string originalFileName = inputFile.Replace(Path.GetFileNameWithoutExtension(inputFile), Path.GetFileNameWithoutExtension(inputFile) + "_original");
                File.Copy(inputFile, originalFileName, true);

                string tempFile = inputFile.Replace(Path.GetFileNameWithoutExtension(inputFile), Path.GetFileNameWithoutExtension(inputFile) + "_temp");
                
                //setup the cpdf commandline parameters
                String cpdf = ConfigurationManager.AppSettings["cpdfExecutable"];
                String cpdf_parameter_1 = " -squeeze ";
                String cpdf_parameter_2 = " -o ";

                System.Diagnostics.Process process = new System.Diagnostics.Process();
                System.Diagnostics.ProcessStartInfo startInfo = new System.Diagnostics.ProcessStartInfo();
                startInfo.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden;

                startInfo.FileName = cpdf;
                startInfo.Arguments = cpdf_parameter_1 + inputFile + cpdf_parameter_2 + tempFile;

                process.StartInfo.CreateNoWindow = true;
                process.StartInfo.RedirectStandardError = true;
                process.StartInfo.RedirectStandardInput = true;
                process.StartInfo.RedirectStandardOutput = true;

                process.StartInfo = startInfo;
                try {
                    process.Start();
                }
                catch (Exception e) { 
                    WriteLog("Coherent PDF Exception: " + e.ToString()); 
                }

                // wait of the cpdf process to complete before initiating file copy
                process.WaitForExit(Convert.ToInt32(ConfigurationManager.AppSettings["cpdfTimeOut"]));

                File.Copy(tempFile, outputFile, true);
                File.Delete(tempFile);

                GC.Collect();
                GC.WaitForPendingFinalizers();
            }
        }


        public static void WriteLog(string errorMsg)
        {
            using (StreamWriter outputFile = new StreamWriter(Path.Combine(System.AppDomain.CurrentDomain.BaseDirectory, "error.txt"), true))
            {
                outputFile.WriteLine(DateTime.Now.ToString("yyyyMMdd_hhmm") + " " + errorMsg);
            }

        }

        public static string GetExstreamControlFilePath(string prefix, string templateCode, string environmentPath, string suffix = ".control")
        {
            if (!suffix.StartsWith("."))
                suffix = "." + suffix;

            string controlFile = prefix + suffix;
            string filePath = environmentPath + prefix + templateCode + suffix;
            if (File.Exists(filePath))
                controlFile = prefix + templateCode + suffix;
            else if (templateCode.Contains("-"))
            {
                templateCode = templateCode.Substring(0, templateCode.IndexOf("-"));
                if (File.Exists(environmentPath + prefix + templateCode + suffix))
                    controlFile = prefix + templateCode + suffix;
                //
            }

            return controlFile;
        }

        public static double CustomRounding(double value, double denominator)
        {
            double result = value / denominator;
            if (result % 1 > 0.8)
                return Math.Round(result, 0);
            else
                return (int)result;
            //
        }

        public static void SendEmail(string batchID, string ErrorMessage)
        {

            SendGridWS.EmailService oMailServer = new SendGridWS.EmailService();
            oMailServer.Url = ConfigurationManager.AppSettings["SendGridURL"];
            SendGridWS.EmailMessage oMailMessage = new SendGridWS.EmailMessage();

            oMailMessage.ApplicationId = "Publisher WS";
            oMailMessage.ClientId = "Publisher WS" + batchID;


            SendGridWS.EmailAddress FromAddress = new SendGridWS.EmailAddress();
            FromAddress.Address = "noreply@investorcom.com";
            oMailMessage.From = FromAddress;



            List<SendGridWS.EmailAddress> ToAddressList = new List<SendGridWS.EmailAddress>();
            SendGridWS.EmailAddress ToAddress = new SendGridWS.EmailAddress();

            string[] tempToEmail = ConfigurationManager.AppSettings["InternalErrorEmail"].ToString().Split(';');
            for (int q = 0; q < tempToEmail.Length; q++)
            {
                ToAddress = new SendGridWS.EmailAddress();
                ToAddress.Address = tempToEmail[q];
                ToAddressList.Add(ToAddress);
            }


            oMailMessage.To = ToAddressList.ToArray();
            oMailMessage.Subject = ConfigurationManager.AppSettings["EmailSubject"];
            oMailMessage.TextBody = ErrorMessage;

            oMailServer.Send(oMailMessage);
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern int GetShortPathName(String pathName, StringBuilder shortName, int cbShortName);
    }
}



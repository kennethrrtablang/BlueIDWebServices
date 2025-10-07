using BlueIDWebServices.Process;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace BlueIDWebServices
{
    public partial class AODAHarness : System.Web.UI.Page
    {
        private const string InputFolder = @"C:\temp\input";
        private const string OutputFolder = @"C:\temp\output";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                string dirPath = InputFolder;
                DirectoryInfo di = new DirectoryInfo(dirPath);
                FileInfo[] pdfFiles = di.GetFiles("*.pdf");

                foreach (FileInfo fi in pdfFiles)
                {
                    string filePath = Path.Combine(dirPath, fi.Name);
                    string jsonReq = CrawfordAPI.PrepareJson(filePath, "IC_CL_MRFP", "IC_CL_MRFP");  //IC_FSBook - IC_MRFP - IC_CL_MRFP

                    inputFile.Text = filePath;
                    tbContents.Text = jsonReq;
                }
            }
        }

        protected void bProcess_Click(object sender, EventArgs e)
        {
            try
            {
                var pdfAODAResult = CrawfordAPI.ConvertToAODAPdf(tbContents.Text, "1");

                string path = Path.Combine(OutputFolder, "AODA-" + Path.GetFileName(inputFile.Text));

                using (var fs = new FileStream(path, FileMode.CreateNew))
                {
                    pdfAODAResult.CopyTo(fs);
                }

                txtResult.Text = path + ", file created in output folder with success!";
            }
            catch (Exception ex)
            {
                if (ex.InnerException != null)
                {
                    txtResult.Text = ex.InnerException.Message;
                }
                else
                    txtResult.Text = ex.Message;
            }
        }
    }
}
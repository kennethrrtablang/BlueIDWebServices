using System;
using System.Web;
using System.Xml.Linq;

namespace BlueIDWebServices
{
    public partial class TestHarness : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!Request.Url.ToString().ToUpper().Contains("LOCALHOST"))
                Response.Redirect("Default.aspx");
        }

        protected void bProcess_Click(object sender, EventArgs e)
        {
            string xmlFileContents = String.Empty;
            if (tbContents.Text.Length > 0)
                xmlFileContents = tbContents.Text;            

            System.Xml.XmlDocument xmlDoc = default(System.Xml.XmlDocument);
            xmlDoc = new System.Xml.XmlDocument();
            xmlDoc.LoadXml(xmlFileContents);

            XElement xElement = null;

            try
            {
                using (Services s = new Services())
                {
                    if (cbIsBatch.Checked)
                        xElement = s.BatchRequest(xmlDoc, false);
                    else
                        xElement = s.CreateDocument(xmlDoc);
                    //
                }

                if (xElement != null)
                {
                    if (cbIsBatch.Checked)
                        lXElement.Text = xElement.Value;
                    else
                        KielLib.WebUtilities.SaveFileToClient("Output.pdf", Convert.FromBase64String(xElement.Value));
                    //
                }
            }
            catch (Exception ex)
            {
                lXElement.Text = ex.ToString().Replace(Environment.NewLine, "<br />");
            }
        }
    }
}
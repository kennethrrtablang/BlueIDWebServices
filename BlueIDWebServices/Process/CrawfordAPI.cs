using BlueIDWebServices.Code;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web;

namespace BlueIDWebServices.Process
{
    public class CrawfordAPI
    {
        /// <summary>
        /// Takes PDF input JSON source and calls Crawford API and send stream result back after converting to AODA
        /// </summary>
        /// <param name="pdfFileJson"></param>
        /// <param name="batchId"></param>
        /// <returns>Stream back result with AODA tags</returns>
        public static Stream ConvertToAODAPdf(string pdfFileJson, string batchId)
        {
            using (var client = new HttpClient())
            {
                client.Timeout = TimeSpan.FromMinutes(60);

                try
                {
                    var reqContent = new StringContent(pdfFileJson, Encoding.UTF8, "application/json");
                    var result = client
                    .PostAsync(ConfigurationManager.AppSettings["CrawfordEndPoint"], reqContent)
                    .Result;

                    if (result.StatusCode == System.Net.HttpStatusCode.OK)
                        return result.Content.ReadAsStreamAsync().Result;
                    else
                    {
                        Utilities.WriteLog("Error while calling Crawford API for batchid: " + batchId + " - " + result.StatusCode.ToString() + " - " + result.ReasonPhrase);
                        Utilities.SendEmail(batchId, "Error while calling Crawford API for batch id " + batchId + " - " + result.StatusCode.ToString() + " - " + result.ReasonPhrase);
                    }
                }
                catch (Exception ex)
                {
                    Utilities.WriteLog("Error while calling Crawford API for batch id: " + batchId + " - " + ex.Message + "-" + ex.StackTrace);
                    Utilities.SendEmail(batchId, "Error while calling Crawford API for batch id: " + batchId + " - " + ex.Message + "-" + ex.StackTrace);
                }
            }

            return null;
        }
        public static string PrepareJson(string filePath, string ctiParm, string icfParm)
        {
            dynamic ctiParameters = new JObject();
            ctiParameters.configDefinition = ctiParm; //"IC_FSBook";

            dynamic icfParameters = new JObject();
            icfParameters.configDefinition = icfParm; //"IC_FSBook";

            dynamic properties = new JArray();
            dynamic document = new JObject();
            document.base64Bytes = GetPDFEncodedString(filePath);
            document.ctiParameters = ctiParameters;
            document.icfParameters = icfParameters;
            document.mimeType = "application/pdf";
            document.properties = properties;
            document.serverDefinition = "urlRepository";
            document.ua = "true";

            JArray documentArray = new JArray();
            documentArray.Add(document);

            dynamic request = new JObject();
            request.document = documentArray;

            dynamic obj = new JObject();
            obj.request = request;

            var jsonString = Newtonsoft.Json.JsonConvert.SerializeObject(obj);
            return jsonString;
        }

        private static String GetPDFEncodedString(string filePath)
        {
            byte[] AsBytes = System.IO.File.ReadAllBytes(filePath);
            return Convert.ToBase64String(AsBytes);
        }

    }
}
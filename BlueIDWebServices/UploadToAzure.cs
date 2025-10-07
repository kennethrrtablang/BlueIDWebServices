
using BlueIDWebServices.Code;
using iTextSharp.text.pdf;
using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.Storage.Blob;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Web;

namespace BlueIDWebServices
{
    public class UploadToAzure
    {
        public const string ACCOUNT_NAME = "UploadToAzure.AccountName";
        public const String CONTAINER_NAME = "UploadToAzure.ContainerName";
        public const String BLOB_NAME = "UploadToAzure.BlobName";
        public const String COMPRESS = "UploadToAzure.Compress";
        public const String ZIP_OUTPUT_FILE_NAME = "UploadToAzure.ZipOutputFileName";
        public const String INCLUDE_FILE = "UploadToAzure.Include.File.";
        public const String INCLUDE_NAME = "UploadToAzure.Include.Name.";
        public readonly static Microsoft.WindowsAzure.Storage.RetryPolicies.IRetryPolicy StorageAccountRetryPolicy = new Microsoft.WindowsAzure.Storage.RetryPolicies.ExponentialRetry();
        private String accountName;
        private String containerName;
        private String blobName;
        private String compress;
        private String zipOutputFileName;

        private List<String> includeFiles = new List<String>();
        private List<String> includeNames = new List<String>();

        public string IsAODA { get; set; }
        public string UseDefaultFileName { get; set; }
        public int BatchId { get; set; }

        public string Excute(string args, string BatchID)
        {
            //StreamWriter w = File.AppendText(Path.Combine(System.Web.Hosting.HostingEnvironment.ApplicationPhysicalPath, "jleeLog.txt"));
            //w.WriteLine("Start Uploding Azure " + DateTime.Now + "*****" + args);
            //w.Close();

            try
            {
                if (readProperties(args))
                {
                    run(BatchID);
                }

                //w = File.AppendText(Path.Combine(System.Web.Hosting.HostingEnvironment.ApplicationPhysicalPath, "jleeLog.txt"));
                //w.WriteLine("DONE Uploding Azure " + DateTime.Now + "*****" + args);
                //w.Close();

                return "Success: " + (new TimeSpan(DateTime.Now.Ticks)).TotalMilliseconds.ToString() + "ms";
            }
            catch (Exception ex)
            {

                StreamWriter w = File.AppendText(Path.Combine(System.Web.Hosting.HostingEnvironment.ApplicationPhysicalPath, "Log.txt"));
                w.WriteLine(DateTime.Now + " **Error Excute csharp *** :  " + ex.ToString());
                w.Close();

                return "Error: " + ex.Message;
            }
        }

        /// <summary>
        /// Read properties from propertis file and assignto respective properties
        /// </summary>
        /// <param name="propertiesFileName">property file path</param>
        /// <returns>True if the property file read sucessfully, false otherwise</returns>
        public bool readProperties(String propertiesFileName)
        {
            string contents = File.ReadAllText(propertiesFileName, Encoding.GetEncoding("iso-8859-1"));

            var splitContents = contents.Split(new[] { "\r\n", "\r", "\n" },
            StringSplitOptions.None)
            .Select(x => x.Split('='));

            var dict = splitContents.Where(x => x[0] != "").ToDictionary(x => x[0], x => x[1]);

            this.accountName = dict["UploadToAzure.AccountName"];
            this.containerName = dict["UploadToAzure.ContainerName"];
            this.blobName = dict["UploadToAzure.BlobName"];
            this.compress = dict["UploadToAzure.Compress"];
            this.zipOutputFileName = dict["UploadToAzure.ZipOutputFileName"];

            for (int i = 0; i <= dict.Count() - 1; i++)
            {
                String includeFile = null;
                String includeName = null;

                if (dict.ContainsKey("UploadToAzure.Include.File." + i))
                {
                    includeFile = dict["UploadToAzure.Include.File." + i];
                    includeName = dict["UploadToAzure.Include.Name." + i];
                }

                if (File.Exists(includeFile))
                {
                    this.includeFiles.Add(includeFile);
                    this.includeNames.Add(includeName);
                }
            }

            return true;
        }

        public void run(string BatchID)
        {
            string sourceFileToUpload = null;

            if (this.compress.ToLower().Equals("true"))
            {
                CreateZip();
                sourceFileToUpload = this.zipOutputFileName;
            }
            else if (this.includeFiles.Count == 1)
            {
                sourceFileToUpload = this.includeFiles[0];
            }
            else if (this.includeFiles.Count > 0)
            {
                sourceFileToUpload = this.includeFiles[0];
            }

            saveToAzureStorage(sourceFileToUpload, BatchID);
        }


        public void run(String accountName, String containerName, String uploadName, String compress, String singlePDF, String inputFile, String outputDir, string BatchID)
        {
            this.accountName = accountName;
            this.containerName = containerName;
            this.blobName = uploadName + ".zip";
            this.compress = compress;
            this.zipOutputFileName = outputDir;

            if ((compress.ToLower().Equals("true")) && (singlePDF.ToLower().Equals("false")))
            {
                createMultiFileZip(inputFile);
            }
            else if ((compress.ToLower().Equals("true")) && (singlePDF.ToLower().Equals("true")))
            {
                createSingleFileZip(inputFile, uploadName + ".pdf");
            }

            saveToAzureStorage(outputDir, BatchID);
        }


        private void createSingleFileZip(String inputFile, String zipEntryName)
        {
            if (File.Exists(inputFile))
            {
                this.includeFiles.Add(inputFile);
                this.includeNames.Add(zipEntryName);
            }

            CreateZip();
        }

        private void createMultiFileZip(String inputFile)
        {
            string contents = File.ReadAllText(inputFile, Encoding.GetEncoding("iso-8859-1"));


            var splitContents = contents.Split(new[] { "\r\n", "\r", "\n" },
            StringSplitOptions.None)
            .Select(x => x.Split('\t'));

            var dict = splitContents.Where(x => x[0] != "").ToDictionary(x => x[0], x => x[2]);

            for (int i = 0; i <= dict.Count() - 1; i++)
            {
                String includeFile = dict.Keys.ElementAt(i);
                String includeName = dict.Values.ElementAt(i);

                if (File.Exists(includeFile))
                {
                    this.includeFiles.Add(includeFile);
                    this.includeNames.Add(includeName);
                }
            }

            CreateZip();
        }

        /// <summary>
        /// Create zip file from included files 
        /// </summary>
        private void CreateZip()
        {
            using (ZipArchive newFile = ZipFile.Open(this.zipOutputFileName, ZipArchiveMode.Create))
            {
                HashSet<String> zipNames = new HashSet<String>();
                int j = 0;
                for (int i = 0; i < this.includeFiles.Count; i++)
                {
                    string file = this.includeFiles[i];

                    String entryName = (String)this.includeNames[i];

                    // if AODA enable for document type, zip the AODA version from Crawford API
                    if (Path.GetExtension(file).ToUpper() == ".PDF" && IsAODA == "Y")
                    {
                        int noOfPages = 0;
                        int fileLenght = 0;

                        file = file.Replace(".pdf", "-AODA.pdf");
                        
                        //if (UseDefaultFileName == "Y")
                        //    entryName = entryName.Replace(".pdf", "-AODA.pdf");

                        using (PdfReader pdfReader = new PdfReader(file))
                        {
                            noOfPages = pdfReader.NumberOfPages;
                            fileLenght = Convert.ToInt32(Math.Round(Convert.ToDouble(pdfReader.FileLength), 0));
                        }

                        //save meta data AODA document back to database
                        DBCrudCalls.SaveAODAPdfMedtaData(BatchId, entryName, Convert.ToInt32(fileLenght / 1024), noOfPages, DateTime.Now);
                    }

                    /* Date : 21-9-2018 Name : samina */
                    /*Resolved issue PDFs receiving numbers in batches in staging*/
                    // Add files with unique file names 
                    Boolean makeUnique = !zipNames.Add(entryName);
                    newFile.CreateEntryFromFile(file, (makeUnique ? ++j + "-" : "") + entryName);
                }
            }

            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        /// <summary>
        /// Saves a FileStream to Azure blob storage
        /// </summary>
        /// <param name="fileName">The filename of the document to save</param>
        /// <returns>True if the file was saved sucessfully, false otherwise</returns>
        public bool saveToAzureStorage(string file, string BatchID)
        {

            try
            {

                if (!String.IsNullOrWhiteSpace(containerName) && !String.IsNullOrWhiteSpace(blobName))
                {
                    // Retrieve storage account from connection string.
                    String storageConnectionString = getConnectionString();
                    CloudStorageAccount storageAccount = CloudStorageAccount.Parse(storageConnectionString);

                    // Create the blob client.
                    CloudBlobClient blobClient = storageAccount.CreateCloudBlobClient();
                    blobClient.DefaultRequestOptions.RetryPolicy = StorageAccountRetryPolicy;

                    // Retrieve reference to a previously created container.
                    CloudBlobContainer container = blobClient.GetContainerReference(containerName);

                    if (!container.Exists())
                    {
                        container.Create();
                    }

                    // Retrieve reference to a blob
                    CloudBlockBlob blockBlob = container.GetBlockBlobReference(blobName);
                    // Create or overwrite the blob with contents from the stream
                    FileStream streamToSave = new FileStream(file, FileMode.Open);
                    streamToSave.Seek(0, SeekOrigin.Begin);

                    blockBlob.UploadFromStream(streamToSave);

                    //10200214 Once everything is uploaded to Azure, it needs to update DB because the batchProcess loses connection after certain min. 
                    using (SqlConnection conn = new SqlConnection(ConfigurationManager.AppSettings["FDPublisherCon"]))
                    {
                        conn.Open();
                        using (SqlCommand cmd = new SqlCommand("sp_UPDATE_BATCH_FROM_WS", conn))
                        {
                            cmd.CommandType = CommandType.StoredProcedure;
                            cmd.Parameters.Add(new SqlParameter("@batchID", BatchID));
                            cmd.Parameters.Add(new SqlParameter("@percentComplete", 100));
                            cmd.Parameters.Add(new SqlParameter("@message", "Complete"));
                            cmd.Parameters.Add(new SqlParameter("@completedBatchFilename", Path.GetFileName(file)));

                            cmd.ExecuteNonQuery();
                        }
                    }



                    return true;
                }
            }
            catch (Exception e)
            {

                StreamWriter w = File.AppendText(Path.Combine(System.Web.Hosting.HostingEnvironment.ApplicationPhysicalPath, "Log.txt"));
                w.WriteLine(DateTime.Now + "***  Upload to Azure error : " + e.ToString());
                w.Close();
            }


            return false;
        }

        private string getConnectionString()
        {

            if ("publisherdevestorage".Equals(this.accountName))
            {
                return "DefaultEndpointsProtocol=https;AccountName=" + this.accountName + ";" + "AccountKey=YgoObXx7WKmHdxNlUBlulkZVzBLl0AT/m5/JZ5+5JVpodTPQ7QdbQXQ+NZr2EYE/wBjUCZORtmVNka25dmEG4g==";
            }
            if ("publisherdev".Equals(this.accountName))
            {
                return "DefaultEndpointsProtocol=http;AccountName=" + this.accountName + ";" + "AccountKey=0a3rQO4ahSGrESwLWuTbOo8l+5E+n2Dvboaq1kiTcj+t5URHmdnvjfJCAxWJo2A12vqR2uH67nqobIeoSHotVg==";
            }
            if ("publisherproduction".Equals(this.accountName))
            {
                return "DefaultEndpointsProtocol=http;AccountName=" + this.accountName + ";" + "AccountKey=Og4xDJvQN4TCEsFXaB8BLI65CW9UOSOKKk2FMEij6rUSSdg1df9GGVweAnXiHwKiaQnK0QYpNAluNpVh6j/vHA==";
            }
            if ("publisherqa".Equals(this.accountName))
            {
                return "DefaultEndpointsProtocol=http;AccountName=" + this.accountName + ";" + "AccountKey=99Xpfjhst2Oh1ZC5iKWR7QXRfDxWgampoL/c4pzEc/QM4PA9ijBtNAFfWaJ9cXZyQQxS6c++J9wwNoicSKj+rg==";
            }
            if ("publisherstaging".Equals(this.accountName))
            {
                return "DefaultEndpointsProtocol=http;AccountName=" + this.accountName + ";" + "AccountKey=MW5VvGGbHpo9hDZ/LcJoVhILIEe7LQ7MKWCssT1YBmjXLabwZ4kbr3fhbyCbne4Y6G3ohLbkwgrZi47KfbrxfQ==";
            }
            if ("publisherstagingstorage".Equals(this.accountName))
            {
                return "DefaultEndpointsProtocol=http;AccountName=" + this.accountName + ";" + "AccountKey=QhUiW5y3jKF5Y7V7BQtq3ev01/57GbcLBuvTyBDFdo3xZo7xNZdrUptLTmrRIfEj9rolCrGlTrSfZelSulFz1g==";
            }
            if ("publisherqastorage".Equals(this.accountName))
            {
                return "DefaultEndpointsProtocol=http;AccountName=" + this.accountName + ";" + "AccountKey=RnlUV4PwM8ISgH77xzjHG/ScCjEgHUvsogpi51LLCbEmhwMomzM5Le3Kty86VMNxiycDZcOAWUyJQry+rHEdAg==";
            }
            if ("publisherprodstorage".Equals(this.accountName))
            {
                return "DefaultEndpointsProtocol=http;AccountName=" + this.accountName + ";" + "AccountKey=2wbfXyMn1flf8YkPxcKWe3itxdwv0pK96joKmmZHTHDN5O6fXpqeST8c/6QQbtR3lcsGWRk/NKUvvtHAW9Kq7Q==";
            }


            ////////if ("publisherdemo".Equals(this.accountName))
            ////////{
            ////////    return "DefaultEndpointsProtocol=http;AccountName=" + this.accountName + ";" + "AccountKey=0a3rQO4ahSGrESwLWuTbOo8l+5E+n2Dvboaq1kiTcj+t5URHmdnvjfJCAxWJo2A12vqR2uH67nqobIeoSHotVg==";
            ////////}
            ////////if ("publisherproduction".Equals(this.accountName))
            ////////{
            ////////    return "DefaultEndpointsProtocol=http;AccountName=" + this.accountName + ";" + "AccountKey=Og4xDJvQN4TCEsFXaB8BLI65CW9UOSOKKk2FMEij6rUSSdg1df9GGVweAnXiHwKiaQnK0QYpNAluNpVh6j/vHA==";
            ////////}
            ////////if ("publisherqa".Equals(this.accountName))
            ////////{
            ////////    return "DefaultEndpointsProtocol=http;AccountName=" + this.accountName + ";" + "AccountKey=99Xpfjhst2Oh1ZC5iKWR7QXRfDxWgampoL/c4pzEc/QM4PA9ijBtNAFfWaJ9cXZyQQxS6c++J9wwNoicSKj+rg==";
            ////////}
            ////////if ("publisherstaging".Equals(this.accountName))
            ////////{
            ////////    return "DefaultEndpointsProtocol=http;AccountName=" + this.accountName + ";" + "AccountKey=MW5VvGGbHpo9hDZ/LcJoVhILIEe7LQ7MKWCssT1YBmjXLabwZ4kbr3fhbyCbne4Y6G3ohLbkwgrZi47KfbrxfQ==";
            ////////}
            ////////if ("publisherstagingstorage".Equals(this.accountName))
            ////////{
            ////////    return "DefaultEndpointsProtocol=http;AccountName=" + this.accountName + ";" + "AccountKey=QhUiW5y3jKF5Y7V7BQtq3ev01/57GbcLBuvTyBDFdo3xZo7xNZdrUptLTmrRIfEj9rolCrGlTrSfZelSulFz1g==";
            ////////}
            ////////if ("publisherqastorage".Equals(this.accountName))
            ////////{
            ////////    return "DefaultEndpointsProtocol=http;AccountName=" + this.accountName + ";" + "AccountKey=RnlUV4PwM8ISgH77xzjHG/ScCjEgHUvsogpi51LLCbEmhwMomzM5Le3Kty86VMNxiycDZcOAWUyJQry+rHEdAg==";
            ////////}
            ////////if ("publisherdemostorage".Equals(this.accountName))
            ////////{
            ////////    return "DefaultEndpointsProtocol=http;AccountName=" + this.accountName + ";" + "AccountKey=IlRsumxUwHSAVOJhiyqoStsKjbRqolCXcF5xWT4r8jJiE2IwK37NnlovAWfGmwQN/e6jgNZAJ5Hrob/J2WBZEg==";
            ////////}
            ////////if ("publisherprodstorage".Equals(this.accountName))
            ////////{
            ////////    return "DefaultEndpointsProtocol=http;AccountName=" + this.accountName + ";" + "AccountKey=2wbfXyMn1flf8YkPxcKWe3itxdwv0pK96joKmmZHTHDN5O6fXpqeST8c/6QQbtR3lcsGWRk/NKUvvtHAW9Kq7Q==";
            ////////}
            return null;
        }
    }
}

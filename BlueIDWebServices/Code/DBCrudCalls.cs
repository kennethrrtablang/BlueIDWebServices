using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web;

namespace BlueIDWebServices.Code
{
    public static class DBCrudCalls
    {
        public static bool SaveAODAPdfMedtaData(int batchId, string fileName, int fileSize, int numberOfPages,
            DateTime timeOfProduction)
        {
            bool result = true;
            try
            {
                using (SqlConnection conn = new SqlConnection(ConfigurationManager.AppSettings["FDPublisherCon"]))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand("sp_SAVE_AODA_PDF_INFO", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.Add(new SqlParameter("@BATCH_ID", batchId));
                        cmd.Parameters.Add(new SqlParameter("@FILE_NAME", fileName));
                        cmd.Parameters.Add(new SqlParameter("@FILE_SIZE", fileSize));
                        cmd.Parameters.Add(new SqlParameter("@NO_PAGES", numberOfPages));
                        cmd.Parameters.Add(new SqlParameter("@TIME_OF_PRODUCTION", timeOfProduction));
                        cmd.Parameters.Add("@newID", SqlDbType.Int).Direction = ParameterDirection.Output;

                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                result = false;
                Utilities.WriteLog("Error while saving AODA meta data: " + ex.Message);
                Utilities.SendEmail(batchId.ToString(), "Error while saving AODA meta data: " + ex.Message);
            }

            return result;
        }
    }
}
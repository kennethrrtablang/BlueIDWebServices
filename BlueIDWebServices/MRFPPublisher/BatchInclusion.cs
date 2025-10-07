namespace BlueIDWebServices.MRFPPublisher
{
    public class BatchInclusion
    {
        public BatchInclusion(string fileRequestID, string name, string filename, string book, string documentCode, CacheResource cacheRes)
        {
            FileRequestID = fileRequestID;
            Name = name;
            FileName = filename;
            Book = book;
            DocumentCode = documentCode;
            CacheResource = cacheRes;
        }

        public string FileRequestID { get; private set; }
        public string Name { get; private set; }
        public string FileName { get; private set; }
        public string Book { get; private set; }
        public string DocumentCode { get; private set; }
        public CacheResource CacheResource { get; private set; }
    }
}
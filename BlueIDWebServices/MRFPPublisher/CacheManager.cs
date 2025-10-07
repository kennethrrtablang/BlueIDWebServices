using System.IO;

namespace BlueIDWebServices.MRFPPublisher
{
    public class CacheManager
    {
        private string _cachePath;
        private string _cachePdfDir;
        private string _cacheXmlDir;
        private string _cacheInfoDir;

        public CacheManager(string path)
        {
            //_cachePath = path;
            //_cachePdfDir = path + "pdf/";
            //_cacheXmlDir = path + "xml/";
            //_cacheInfoDir = path + "info/";

            _cachePath = path;
            _cachePdfDir = Path.Combine(path, "pdf");
            _cacheXmlDir = Path.Combine(path, "xml");
            _cacheInfoDir = Path.Combine(path, "info");
        }

        public CacheResource LoadFromCache(string fileRequestID)
        {
            //return new CacheResource(_cachePdfDir + fileRequestID + ".pdf",
            //                         _cacheInfoDir + fileRequestID + ".txt",
            //                         _cacheXmlDir + fileRequestID + ".request.xml",
            //                         _cacheXmlDir + fileRequestID + ".default.xml");

            return new CacheResource(Path.Combine(_cachePdfDir , fileRequestID + ".pdf"),
                                  Path.Combine(_cacheInfoDir , fileRequestID + ".txt"),
                                  Path.Combine(_cacheXmlDir , fileRequestID + ".request.xml"),
                                  Path.Combine(_cacheXmlDir , fileRequestID + ".default.xml"));
        }

        public void Cleanup(ref CacheResource res)
        {
            if (res.PdfFileExists)
                File.Delete(res.PdfFileName);
            if (res.InfoFileExists)
                File.Delete(res.InfoFileName);
            if (res.RequestXmlFileExists)
                File.Delete(res.RequestXmlFileName);
            if (res.DefaultXmlFileExists)
                File.Delete(res.DefaultXmlFileName);
            //
        }
    }
}
using System.Collections;

namespace BlueIDWebServices.Code
{
    public class TransformColumnData
    {
        public string DocmapID { get; set; }
        public ArrayList RowNodes { get; set; }

        public TransformColumnData()
        {
            RowNodes = new ArrayList();
        }
    }
}
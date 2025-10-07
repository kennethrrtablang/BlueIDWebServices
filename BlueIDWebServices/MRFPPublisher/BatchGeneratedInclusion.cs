namespace BlueIDWebServices.MRFPPublisher
{
    public class BatchGeneratedInclusion
    {
        public BatchGeneratedInclusion(string name, string filename)
        {
            Name = name;
            FileName = filename;
        }

        public string Name { get; private set; }
        public string FileName { get; private set; }
    }
}
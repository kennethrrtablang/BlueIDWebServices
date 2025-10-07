using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace BlueIDWebServices.Code
{
    public static class Constants
    {
        public static string SEVERE = "severe";
        public static string SEVERE_JOB = "severe.job";
        public static string SEVERE_TEMPLATE = "severe.template";

        public static string DEBUG = "debug";
        public static string DEBUG_JOB = "debug.job";
        public static string DEBUG_TEMPLATE = "debug.template";

        public static string BATCH_TYPE_BOOK = "Book";
        public static string BATCH_TYPE_PACKAGE = "Package";
        public static string TAB = "\t";

        public const string REQUEST_ID = "RequestID";
        public const string COMPRESS = "compress";
        public const string SINGLE_PDF = "singlePDF";
        public const string CULTURE_CODE = "CultureCode";
        public const string CREATE_DATE = "CreateDate";
        public const string TEMPLATE_LAYOUT = "Template.Layout";
        public const string SINGLE_PDF_FILE_NAME = "singlePdfFileName";
        public const string COMPRESSED_FILE_NAME = "compressedFileName";
        public const string CONTAINER_NAME = "ContainerName";
        public const string ACCOUNT_NAME = "AccountName";
        public const string BLOB_NAME = "BlobName";

        public const string BOOK_SECTION_S1 = "Book.SectionS1";
        public const string BOOK_SECTION_S2 = "Book.SectionS2";
        public const string BOOK_SECTION_S3 = "Book.SectionS3";
        public const string BOOK_SECTION_S4 = "Book.SectionS4";
        public const string BOOK_SECTION_S5 = "Book.SectionS5";
        public const string BOOK_SECTION_S6 = "Book.SectionS6";
        public const string BOOK_SECTION_S7 = "Book.SectionS7";

        public const string JOB_TYPE_BOOK = "BatchRequest.Book";
        public const string JOB_TYPE_DOCUMENT = "CreateDocument.Doc";
        public const string JOB_TYPE_MULTIBOOK = "BatchRequest.Multibook";
        public const string JOB_TYPE_PACKAGE = "BatchRequest.Package";

        public const string DOCUMENT_MAP_ID = "DocmapID";
        public const string DOCUMENT_REQUEST_ID = "RequestID";
        public const string DOCUMENT_TEMPLATE_CODE = "TemplateCode";
        public const string DOCUMENT_BASE_NAME = "DocumentBaseName";

        public const string CHART_BASE_NAME = "ChartBaseName";
        public const string CHART_TEMPLATE_FILE_NAME = "ChartTemplateFileName";

        public const string FILE_CATEGORY_INPUT = "Category.Input";
        public const string FILE_CATEGORY_OUTPUT = "Category.Output";
        public const string FILE_CATEGORY_EXSTREAM = "Category.ExstreamLog";
        public const string FILE_CATEGORY_TRACE = "Category.Trace";
        public const string FILE_CATEGORY_CACHE = "Category.Cache";
    }
}
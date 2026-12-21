namespace WillianSuporte.Exception.ExceptionBase
{
    public abstract class WillianSuporteException : SystemException
    {
        protected WillianSuporteException(string message) : base(message) { }
        public abstract int StatusCode { get; }
        public abstract List<string> GetErrors();
    }
}

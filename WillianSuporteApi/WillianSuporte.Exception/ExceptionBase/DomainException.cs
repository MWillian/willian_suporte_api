using System.Net;

namespace WillianSuporte.Exception.ExceptionBase
{
    public class DomainException : WillianSuporteException
    {
        private readonly string _errorMessage;
        public override int StatusCode => (int)HttpStatusCode.UnprocessableEntity;
        public DomainException(string errorMessage) : base(string.Empty)
        {
            _errorMessage = errorMessage;
        }
        public override List<string> GetErrors()
        {
            return [_errorMessage];
        }
    }
}

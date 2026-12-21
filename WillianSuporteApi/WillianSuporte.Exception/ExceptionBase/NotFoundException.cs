using System.Net;

namespace WillianSuporte.Exception.ExceptionBase
{
    public class NotFoundException : WillianSuporteException
    {
        private readonly string _errorMessage;
        public override int StatusCode => (int)HttpStatusCode.NotFound;
        public NotFoundException(string errorMessage) : base(errorMessage)
        {
            _errorMessage = errorMessage;
        }
        public override List<string> GetErrors()
        {
            return [_errorMessage];
        }
    }
}

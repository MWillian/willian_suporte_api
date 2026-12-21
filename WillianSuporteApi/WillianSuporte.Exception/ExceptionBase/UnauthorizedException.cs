using System.Net;

namespace WillianSuporte.Exception.ExceptionBase
{
    public class UnauthorizedException : WillianSuporteException
    {
        private readonly string _errorMessage;
        public override int StatusCode => (int)HttpStatusCode.Unauthorized;
        public UnauthorizedException(string errorMessage) : base(errorMessage)
        {
            _errorMessage = errorMessage;
        }
        public override List<string> GetErrors()
        {
            return [_errorMessage];
        }
    }
}

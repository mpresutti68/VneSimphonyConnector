using Micros.PosCore.Extensibility;

namespace VneSimphonyConnector
{
    public class ApplicationFactory : IExtensibilityAssemblyFactory
    {
        public ExtensibilityAssemblyBase Create(IExecutionContext context)
        {
            return new Application(context);
        }

        public void Destroy(ExtensibilityAssemblyBase app) => app.Destroy();
    }
}

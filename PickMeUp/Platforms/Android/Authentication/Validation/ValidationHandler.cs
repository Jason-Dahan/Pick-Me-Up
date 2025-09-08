namespace PickMeUp.Shared.Validation
{

    //Defines the functionality and structure of the Chain of Responsibility nodes
    public abstract class ValidationHandler<T>
    {
        private ValidationHandler<T>? _next;
        public ValidationHandler<T> SetNext(ValidationHandler<T> next) 
        { 
            _next = next;
            return next;
        }

        public string? Handle(T value)
        {
            var err = Validate(value);
            return err ?? _next?.Handle(value);
        }

        protected abstract string? Validate(T value);
    }
}

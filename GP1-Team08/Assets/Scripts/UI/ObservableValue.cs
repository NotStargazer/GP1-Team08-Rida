namespace UI
{
    public record ObservableValue<T>
    {
        public delegate void ObserverAction(T value);
        
        private T _value;
        private ObserverAction _action;

        public ObservableValue(T v)
        {
            _value = v;
            _action = null;
        }

        public T Value
        {
            set
            {
                _value = value;
                _action?.Invoke(_value);
            }
            get => _value;
        }

        public void AddObserver(ObserverAction function)
        {
            if (_action == null)
            {
                _action = function;
            }
            else
            {
                _action += function;
            }
        }

        public void RemoveObserver(ObserverAction function)
        {
            if (_action == null)
            {
                return;
            }
            
            _action -= function;
        }

        public void ClearObserver()
        {
            _action = null;
        }

        public static implicit operator T(ObservableValue<T> value)
        {
            return value._value;
        }

        public override string ToString()
        {
            return _value.ToString();
        }

        public void SetValueWithoutNotify(T value)
        {
            _value = value;
        }
    }
}

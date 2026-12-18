using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Utility
{
    /// <summary>
    /// Ring array that shuffles when it reaches the end of the ring
    /// </summary>
    public class BagRandomizer<T>
    {
        private int _position;
        private readonly T[] _values;
        public int Count => _values.Length;
        
        public BagRandomizer(ICollection<T> values)
        {
            _values = values.ToArray();
        }


        public T GrabNext()
        {
            var target = _values[_position];
            _position = (_position + 1) % _values.Length;
            if (_position == 0)
            {
                Shuffle();
            }
            return target;
        }

        public T PeekNext()
        {
            return _values[_position];
        }

        /// <summary>
        /// Randomizes bag contents.
        /// </summary>
        /// <param name="bottomRange">Avoids N number of a bottom indices in shuffle.</param>
        public void Shuffle(int bottomRange = 0)
        {
            for (var i = _values.Length - 1; i > bottomRange; i--)
            {
                var j = Random.Range(bottomRange, i + 1);
                (_values[i], _values[j]) = (_values[j], _values[i]);
            }
        }

        public void SwapEnds()
        {
            (_values[0], _values[^1]) = (_values[^1], _values[0]);
        }
    }
}
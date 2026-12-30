using System;
using UnityEngine;

namespace AbeAttributes
{
    /// <summary>
    /// A 2D grid that Unity can save. Unity does not serialize T[,], so use this with
    /// <see cref="TableMatrixAttribute"/> when the data must survive a reload.
    /// </summary>
    [Serializable]
    public class SerializableMatrix<T>
    {
        [SerializeField] private int width;
        [SerializeField] private int height;
        [SerializeField] private T[] cells = Array.Empty<T>();

        public int Width => width;

        public int Height => height;

        public SerializableMatrix()
        {
        }

        public SerializableMatrix(int width, int height)
        {
            Resize(width, height);
        }

        public T this[int x, int y]
        {
            get => cells[GetIndex(x, y)];
            set => cells[GetIndex(x, y)] = value;
        }

        /// <summary>Changes the size and keeps the cells that still fit.</summary>
        public void Resize(int newWidth, int newHeight)
        {
            if (newWidth < 0)
                throw new ArgumentOutOfRangeException(nameof(newWidth));

            if (newHeight < 0)
                throw new ArgumentOutOfRangeException(nameof(newHeight));

            T[] resized = new T[newWidth * newHeight];

            int copyWidth = Math.Min(width, newWidth);
            int copyHeight = Math.Min(height, newHeight);

            for (int y = 0; y < copyHeight; y++)
            {
                for (int x = 0; x < copyWidth; x++)
                    resized[y * newWidth + x] = cells[y * width + x];
            }

            width = newWidth;
            height = newHeight;
            cells = resized;
        }

        private int GetIndex(int x, int y)
        {
            if (x < 0 || x >= width)
                throw new ArgumentOutOfRangeException(nameof(x));

            if (y < 0 || y >= height)
                throw new ArgumentOutOfRangeException(nameof(y));

            return y * width + x;
        }
    }
}

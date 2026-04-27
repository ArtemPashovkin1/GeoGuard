using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;

namespace GeoGuard.Core
{
    /// <summary>
    /// Процедурный шрифт - рисует буквы пикселями без внешних файлов шрифтов.
    /// Каждая буква представлена битовой маской 5x5 пикселей.
    /// </summary>
    public static class BitmapFont
    {
        private static Texture2D _pixel;
        
        // Словарь с битовыми масками для каждой буквы (5 строк по 5 пикселей)
        private static readonly Dictionary<char, int[]> _fontData = new()
        {
            ['0'] = new[] { 0b01110, 0b10001, 0b10001, 0b10001, 0b01110 },
            ['1'] = new[] { 0b00100, 0b01100, 0b00100, 0b00100, 0b01110 },
            ['2'] = new[] { 0b01110, 0b10001, 0b00010, 0b00100, 0b11111 },
            ['3'] = new[] { 0b01110, 0b10001, 0b00110, 0b10001, 0b01110 },
            ['4'] = new[] { 0b10010, 0b10010, 0b11111, 0b00010, 0b00010 },
            ['5'] = new[] { 0b11111, 0b10000, 0b11110, 0b00001, 0b11110 },
            ['6'] = new[] { 0b01110, 0b10000, 0b11110, 0b10001, 0b01110 },
            ['7'] = new[] { 0b11111, 0b00001, 0b00010, 0b00100, 0b00100 },
            ['8'] = new[] { 0b01110, 0b10001, 0b01110, 0b10001, 0b01110 },
            ['9'] = new[] { 0b01110, 0b10001, 0b01111, 0b00001, 0b01110 },
            [' '] = new[] { 0b00000, 0b00000, 0b00000, 0b00000, 0b00000 },
            ['-'] = new[] { 0b00000, 0b00000, 0b11111, 0b00000, 0b00000 },
            ['G'] = new[] { 0b01110, 0b10000, 0b10110, 0b10001, 0b01110 },
            ['O'] = new[] { 0b01110, 0b10001, 0b10001, 0b10001, 0b01110 },
            ['L'] = new[] { 0b10000, 0b10000, 0b10000, 0b10000, 0b11110 },
            ['D'] = new[] { 0b11110, 0b10001, 0b10001, 0b10001, 0b11110 },
            ['W'] = new[] { 0b10001, 0b10001, 0b10101, 0b11111, 0b10001 },
            ['A'] = new[] { 0b01110, 0b10001, 0b11111, 0b10001, 0b10001 },
            ['V'] = new[] { 0b10001, 0b10001, 0b10001, 0b01010, 0b00100 },
            ['E'] = new[] { 0b11111, 0b10000, 0b11110, 0b10000, 0b11111 },
            ['R'] = new[] { 0b11110, 0b10001, 0b11110, 0b10100, 0b10010 },
            ['F'] = new[] { 0b11111, 0b10000, 0b11110, 0b10000, 0b10000 },
            ['T'] = new[] { 0b11111, 0b00100, 0b00100, 0b00100, 0b00100 },
            ['S'] = new[] { 0b01110, 0b10000, 0b01110, 0b00001, 0b11110 },
            ['Y'] = new[] { 0b10001, 0b10001, 0b01110, 0b00100, 0b00100 },
            ['C'] = new[] { 0b01110, 0b10000, 0b10000, 0b10000, 0b01110 },
            ['K'] = new[] { 0b10001, 0b10010, 0b11100, 0b10010, 0b10001 },
            ['I'] = new[] { 0b01110, 0b00100, 0b00100, 0b00100, 0b01110 },
            ['N'] = new[] { 0b10001, 0b11001, 0b10101, 0b10011, 0b10001 },
            ['U'] = new[] { 0b10001, 0b10001, 0b10001, 0b10001, 0b01110 },
            ['M'] = new[] { 0b10001, 0b11011, 0b10101, 0b10001, 0b10001 },
            ['B'] = new[] { 0b11110, 0b10001, 0b11110, 0b10001, 0b11110 },
            ['X'] = new[] { 0b10001, 0b01010, 0b00100, 0b01010, 0b10001 },
            ['J'] = new[] { 0b11111, 0b00010, 0b00010, 0b10010, 0b01100 },
            ['P'] = new[] { 0b11110, 0b10001, 0b11110, 0b10000, 0b10000 },
            ['H'] = new[] { 0b10001, 0b10001, 0b11111, 0b10001, 0b10001 },
            ['+'] = new[] { 0b00000, 0b00100, 0b01110, 0b00100, 0b00000 },
            ['%'] = new[] { 0b10001, 0b10010, 0b00100, 0b01001, 0b10001 },
            ['/'] = new[] { 0b00001, 0b00010, 0b00100, 0b01000, 0b10000 },
            [':'] = new[] { 0b00000, 0b00010, 0b00000, 0b00010, 0b00000 },
        };

        // Инициализация текстуры пикселя для рисования
        public static void Initialize(GraphicsDevice gd)
        {
            _pixel = new Texture2D(gd, 1, 1);
            _pixel.SetData(new[] { Color.White });
        }

        // Отрисовка текста с масштабированием
        public static void DrawString(SpriteBatch sb, string text, Vector2 position, Color color, float scale = 1f)
        {
            if (_pixel == null) return;
            
            float x = position.X;
            int charWidth = 5;
            int charHeight = 5;
            int spacing = (int)(6 * scale);

            foreach (char c in text.ToUpper())
            {
                if (_fontData.TryGetValue(c, out int[] rows))
                {
                    // Рисуем каждый пиксель буквы на основе битовой маски
                    for (int row = 0; row < charHeight; row++)
                    {
                        for (int col = 0; col < charWidth; col++)
                        {
                            if ((rows[row] & (1 << (4 - col))) != 0)
                            {
                                int px = (int)(x + col * scale);
                                int py = (int)(position.Y + row * scale);
                                sb.Draw(_pixel, new Rectangle(px, py, (int)scale, (int)scale), color);
                            }
                        }
                    }
                }
                x += spacing;
            }
        }
    }
}
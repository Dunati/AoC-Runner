using System.Drawing;


public class Map
{
    public static readonly Size Up = new Size(0, 1);
    public static readonly Size Left = new Size(-1, 0);
    public static readonly Size Down = new Size(0, -1);
    public static readonly Size Right = new Size(1, 0);

    public static readonly Size[] Cardinals =
    {
      Up ,
      Left ,
      Down ,
      Right
    };


    public static readonly Size[] CardinalAndDiagonals =
    {
       new Size(0,1),
       new Size(1,1),
       new Size(1,0),
       new Size(1,-1),
       new Size(0,-1),
       new Size(-1,-1),
       new Size(-1,0),
       new Size(-1,1)
    };

    public Map(string str, int border = 0, char border_char = (char)0)
    {
        map = str.ToMap(border: border, border_char: border_char);
        this.border = border;
        this.border_char = border_char;
        Bounds = new Rectangle(border, border, map[0].Length - 2 * border, map.Length - 2 * border);
    }

    public Map(Rectangle bounds, char empty = ' ')
    {
        string line = new string(empty, bounds.Width);
        map = Enumerable.Range(0, bounds.Height).Select(x => line.ToCharArray()).ToArray();
        Bounds = bounds;
        origin = bounds.Location;
    }

    int border;
    Point origin;
    char border_char;
    public char[][] map;

    public Rectangle Bounds { get; private set; }

    public char this[Point p]
    {
        get
        {
            if (Bounds.Contains(p))
            {

                return map[p.Y - origin.Y][p.X - origin.X];
            }
            return border_char;
        }
        set
        {
            if (Bounds.Contains(p))
            {
                map[p.Y - origin.Y][p.X - origin.X] = value;
            }
        }
    }
    public int Count8(Point p, char c)
    {
        return CardinalAndDiagonals.Select(x => this[(p + x)] == c ? 1 : 0).Aggregate((x, y) => x + y);
    }

    public void ForEachAdjacent(Point p, Action<Point> action)
    {
        foreach (var item in Cardinals.Select(x => p + x).Where(x => Bounds.Contains(x)))
        {
            action(item);
        }
    }

    public void ForEach(Action<Point> action)
    {
        for (int y = Bounds.Top; y < Bounds.Bottom; y++)
        {
            for (int x = Bounds.Left; x < Bounds.Right; x++)
            {
                action(new Point(x, y));
            }
        }
    }

    public override string ToString()
    {
        return map.Select(x => new string(x)).Aggregate((x, y) => x + '\n' + y);
    }
}



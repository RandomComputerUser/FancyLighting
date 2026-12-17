namespace FancyLighting.Utils;

internal static class MatrixUtils
{
    public static void Invert2x2Homogeneous(ref Matrix transform)
    {
        var det =
            ((double)transform.M11 * (double)transform.M22)
            - ((double)transform.M12 * (double)transform.M21);

        var inv11 = (double)transform.M22 / det;
        var inv12 = -(double)transform.M12 / det;
        var inv21 = -(double)transform.M21 / det;
        var inv22 = (double)transform.M11 / det;

        transform.M11 = (float)inv11;
        transform.M12 = (float)inv12;
        transform.M21 = (float)inv21;
        transform.M22 = (float)inv22;

        var m41 = (double)transform.M41;
        var m42 = (double)transform.M42;

        transform.M41 = -(float)((inv11 * m41) + (inv21 * m42));
        transform.M42 = -(float)((inv12 * m41) + (inv22 * m42));
    }

    public static void Multiply2x2Homogeneous(
        ref Matrix matrix1,
        ref Matrix matrix2,
        out Matrix result
    )
    {
        var m11 = ((matrix1.M11 * matrix2.M11) + (matrix1.M12 * matrix2.M21));
        var m12 = ((matrix1.M11 * matrix2.M12) + (matrix1.M12 * matrix2.M22));
        var m21 = ((matrix1.M21 * matrix2.M11) + (matrix1.M22 * matrix2.M21));
        var m22 = ((matrix1.M21 * matrix2.M12) + (matrix1.M22 * matrix2.M22));
        var m41 = (
            (matrix1.M41 * matrix2.M11) + (matrix1.M42 * matrix2.M21) + matrix2.M41
        );
        var m42 = (
            (matrix1.M41 * matrix2.M12) + (matrix1.M42 * matrix2.M22) + matrix2.M42
        );
        result = default;
        result.M11 = m11;
        result.M12 = m12;
        result.M21 = m21;
        result.M22 = m22;
        result.M33 = 1f;
        result.M41 = m41;
        result.M42 = m42;
        result.M44 = 1f;
    }
}

using Microsoft.Maui.Graphics.Platform;

namespace KyudoOnLine.Services;

public class ImageProcessor
{
    public static async Task<byte[]> CompressImageAsync(Stream imageStream)
    {
        using var memoryStream = new MemoryStream();
        await imageStream.CopyToAsync(memoryStream);
        var imageBytes = memoryStream.ToArray();

        var image = PlatformImage.FromStream(memoryStream);
        int targetSize = 640;
        var resized = image.Downsize(targetSize, true);

        return resized.AsBytes();
    }

    public static List<PointF> MapDetectionsToTarget(
        RoboflowResponse? response,
        float targetWidth,
        float targetHeight)
    {
        var mappedPoints = new List<PointF>();

        if (response == null)
        {
            System.Diagnostics.Debug.WriteLine("MapDetectionsToTarget: Response is null");
            return mappedPoints;
        }

        var arrowDetections = response.Model1Predictions?.Predictions?
            .Where(p => p.Class == "Arrow-shot")
            .ToList();

        System.Diagnostics.Debug.WriteLine($"Arrow detections count: {arrowDetections?.Count ?? 0}");

        if (arrowDetections == null || !arrowDetections.Any())
        {
            System.Diagnostics.Debug.WriteLine("No arrow detections found");
            return mappedPoints;
        }

        var matoDetection = response.Predictions?.Predictions?
            .FirstOrDefault(p => p.Class == "mato");

        System.Diagnostics.Debug.WriteLine($"Mato detection: {matoDetection != null}");

        if (matoDetection == null)
        {
            System.Diagnostics.Debug.WriteLine("No mato detection found");
            return mappedPoints;
        }

        float detectedMatoCenterX = matoDetection.X;
        float detectedMatoCenterY = matoDetection.Y;
        float detectedMatoRadius = Math.Max(matoDetection.Width, matoDetection.Height) / 2f;

        System.Diagnostics.Debug.WriteLine($"Detected mato - Center: ({detectedMatoCenterX}, {detectedMatoCenterY}), Radius: {detectedMatoRadius}");

        float localMatoCenterX = targetWidth / 2f;
        float localMatoCenterY = targetHeight / 2f;
        float localMatoRadius = 125f / 1.5f;

        System.Diagnostics.Debug.WriteLine($"Local mato - Center: ({localMatoCenterX}, {localMatoCenterY}), Radius: {localMatoRadius}");

        foreach (var arrow in arrowDetections)
        {
            float relativeX = arrow.X - detectedMatoCenterX;
            float relativeY = arrow.Y - detectedMatoCenterY;

            float normalizedX = relativeX / detectedMatoRadius;
            float normalizedY = relativeY / detectedMatoRadius;

            float localX = localMatoCenterX + (normalizedX * localMatoRadius);
            float localY = localMatoCenterY + (normalizedY * localMatoRadius);

            System.Diagnostics.Debug.WriteLine($"Arrow mapped - Original: ({arrow.X}, {arrow.Y}) -> Local: ({localX}, {localY})");

            mappedPoints.Add(new PointF(localX, localY));
        }

        System.Diagnostics.Debug.WriteLine($"Total mapped points: {mappedPoints.Count}");
        return mappedPoints;
    }

    public static List<PointF> MapDetectionsToTargetPrecise(
        RoboflowResponse? response,
        float targetWidth,
        float targetHeight)
    {
        var mappedPoints = new List<PointF>();

        if (response == null)
        {
            System.Diagnostics.Debug.WriteLine("MapDetectionsToTargetPrecise: Response is null");
            return mappedPoints;
        }

        var arrowDetections = response.Model1Predictions?.Predictions?
            .Where(p => p.Class == "Arrow-shot")
            .ToList();

        System.Diagnostics.Debug.WriteLine($"MapDetectionsToTargetPrecise - Arrow detections: {arrowDetections?.Count ?? 0}");

        if (arrowDetections == null || !arrowDetections.Any())
            return mappedPoints;

        var matoDetection = response.Predictions?.Predictions?
            .FirstOrDefault(p => p.Class == "mato");
        var innerMatoDetection = response.Predictions?.Predictions?
            .FirstOrDefault(p => p.Class == "inner_mato");

        System.Diagnostics.Debug.WriteLine($"MapDetectionsToTargetPrecise - inner_mato: {innerMatoDetection != null}, mato: {matoDetection != null}");

        if (matoDetection == null)
        {
            System.Diagnostics.Debug.WriteLine("MapDetectionsToTargetPrecise: No mato detection found");
            return mappedPoints;
        }

        if (innerMatoDetection == null)
        {
            System.Diagnostics.Debug.WriteLine("⚠️ No inner mato - using simplified correction");
            return MapDetectionsToTarget(response, targetWidth, targetHeight);
        }

        float detectedOuterCenterX = matoDetection.X;
        float detectedOuterCenterY = matoDetection.Y;
        float detectedOuterRadiusX = matoDetection.Width / 2f;
        float detectedOuterRadiusY = matoDetection.Height / 2f;
        float detectedOuterRadiusAvg = (detectedOuterRadiusX + detectedOuterRadiusY) / 2f;

        float detectedInnerCenterX = innerMatoDetection.X;
        float detectedInnerCenterY = innerMatoDetection.Y;
        float detectedInnerRadiusX = innerMatoDetection.Width / 2f;
        float detectedInnerRadiusY = innerMatoDetection.Height / 2f;
        float detectedInnerRadiusAvg = (detectedInnerRadiusX + detectedInnerRadiusY) / 2f;

        System.Diagnostics.Debug.WriteLine($"Outer mato - Center: ({detectedOuterCenterX}, {detectedOuterCenterY}), RadiusX: {detectedOuterRadiusX}, RadiusY: {detectedOuterRadiusY}");
        System.Diagnostics.Debug.WriteLine($"Inner mato - Center: ({detectedInnerCenterX}, {detectedInnerCenterY}), RadiusX: {detectedInnerRadiusX}, RadiusY: {detectedInnerRadiusY}");

        float localCenterX = targetWidth / 2f;
        float localCenterY = targetHeight / 2f;
        float localOuterRadius = 125f / 1.5f;
        float localInnerRadius = 12.5f / 1.5f;

        System.Diagnostics.Debug.WriteLine($"Local - Center: ({localCenterX}, {localCenterY}), Outer: {localOuterRadius}, Inner: {localInnerRadius}");

        float outerAspectRatio = detectedOuterRadiusX / detectedOuterRadiusY;
        float radiusRatioDetected = detectedInnerRadiusAvg / detectedOuterRadiusAvg;
        float radiusRatioExpected = localInnerRadius / localOuterRadius;

        System.Diagnostics.Debug.WriteLine($"Outer aspect ratio: {outerAspectRatio:F3}");
        System.Diagnostics.Debug.WriteLine($"Radius ratio - Detected: {radiusRatioDetected:F3}, Expected: {radiusRatioExpected:F3}");

        float ratioDifference = Math.Abs(radiusRatioDetected - radiusRatioExpected);
        if (ratioDifference > 0.02f)
        {
            System.Diagnostics.Debug.WriteLine($" Significant perspective distortion: {ratioDifference:F3}");
        }

        float centerOffsetX = detectedInnerCenterX - detectedOuterCenterX;
        float centerOffsetY = detectedInnerCenterY - detectedOuterCenterY;
        float centerOffsetDistance = (float)Math.Sqrt(centerOffsetX * centerOffsetX + centerOffsetY * centerOffsetY);

        System.Diagnostics.Debug.WriteLine($"Center offset: ({centerOffsetX:F2}, {centerOffsetY:F2}), distance: {centerOffsetDistance:F2}px");

        if (centerOffsetDistance > 5f)
        {
            System.Diagnostics.Debug.WriteLine($" Centers misaligned - perspective or detection error");
        }

        float referenceCenterX = detectedInnerCenterX;
        float referenceCenterY = detectedInnerCenterY;

        foreach (var arrow in arrowDetections)
        {
            System.Diagnostics.Debug.WriteLine($"\n--- Processing arrow at ({arrow.X}, {arrow.Y}) ---");

            float relativeX = arrow.X - referenceCenterX;
            float relativeY = arrow.Y - referenceCenterY;

            System.Diagnostics.Debug.WriteLine($"Relative to center: ({relativeX:F2}, {relativeY:F2})");

            float distance = (float)Math.Sqrt(relativeX * relativeX + relativeY * relativeY);
            float angle = (float)Math.Atan2(relativeY, relativeX);

            System.Diagnostics.Debug.WriteLine($"Polar: distance={distance:F2}px, angle={angle * 180 / Math.PI:F1}°");

            float radiusInDirection = detectedOuterRadiusAvg;

            if (Math.Abs(detectedOuterRadiusX - detectedOuterRadiusY) > 5f)
            {
                float cosAngle = (float)Math.Cos(angle);
                float sinAngle = (float)Math.Sin(angle);
                float a = detectedOuterRadiusX;
                float b = detectedOuterRadiusY;

                float denominator = (float)Math.Sqrt(b * b * cosAngle * cosAngle + a * a * sinAngle * sinAngle);

                if (denominator > 0.001f)
                {
                    radiusInDirection = (a * b) / denominator;
                }

                System.Diagnostics.Debug.WriteLine($"Ellipse radius in direction: {radiusInDirection:F2}px");
            }

            float normalizedDistance = distance / radiusInDirection;

            System.Diagnostics.Debug.WriteLine($"Normalized distance: {normalizedDistance:F3} (1.0 = on edge)");

            float correctedDistance = normalizedDistance;

            float distortionFactor = radiusRatioDetected / radiusRatioExpected;

            if (distortionFactor != 1.0f && normalizedDistance > 0.01f)
            {
                float exponent = (float)Math.Log(distortionFactor) / (float)Math.Log(10.0);
                correctedDistance = (float)Math.Pow(normalizedDistance, 1.0f + exponent * 0.5f);

                System.Diagnostics.Debug.WriteLine($"Radial correction: {normalizedDistance:F3} -> {correctedDistance:F3} (factor: {distortionFactor:F3})");
            }

            float correctedAngle = angle;

            if (centerOffsetDistance > 2f)
            {
                float offsetAngle = (float)Math.Atan2(centerOffsetY, centerOffsetX);
                float angleCorrection = (centerOffsetDistance / detectedOuterRadiusAvg) * normalizedDistance * 0.1f;

                correctedAngle = angle - angleCorrection * (float)Math.Sin(angle - offsetAngle);

                System.Diagnostics.Debug.WriteLine($"Angle correction: {angle * 180 / Math.PI:F1}° -> {correctedAngle * 180 / Math.PI:F1}°");
            }

            float correctedRelativeX = correctedDistance * localOuterRadius * (float)Math.Cos(correctedAngle);
            float correctedRelativeY = correctedDistance * localOuterRadius * (float)Math.Sin(correctedAngle);

            float localX = localCenterX + correctedRelativeX;
            float localY = localCenterY + correctedRelativeY;

            System.Diagnostics.Debug.WriteLine($"Final local: ({localX:F2}, {localY:F2})");
            System.Diagnostics.Debug.WriteLine($"Distance from center: {Math.Sqrt(correctedRelativeX * correctedRelativeX + correctedRelativeY * correctedRelativeY):F2}px");

            mappedPoints.Add(new PointF(localX, localY));
        }

        System.Diagnostics.Debug.WriteLine($"\n✓ Total mapped points: {mappedPoints.Count}");
        return mappedPoints;
    }
}

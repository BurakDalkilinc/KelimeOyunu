import { loadFont } from "@remotion/fonts";
import React from "react";
import {
  AbsoluteFill,
  interpolate,
  spring,
  staticFile,
  useCurrentFrame,
  useVideoConfig,
} from "remotion";

export const FONT = "Pixelify Sans";

loadFont({ family: FONT, url: staticFile("fonts/PixelifySans.ttf") });

// Oyunun HUD'u gibi: koyu, keskin, kalın kontur. Yazı alt üçte birde durur (oyun alanını kapatmaz).
const outline = (px: number, color: string) =>
  [
    [px, 0],
    [-px, 0],
    [0, px],
    [0, -px],
    [px, px],
    [-px, -px],
    [px, -px],
    [-px, px],
  ]
    .map(([x, y]) => `${x}px ${y}px 0 ${color}`)
    .join(", ");

export const Caption: React.FC<{
  text: string;
  accent?: string;
  size?: number;
  position?: "bottom" | "center";
}> = ({ text, accent = "#ffffff", size = 96, position = "bottom" }) => {
  const frame = useCurrentFrame();
  const { fps, durationInFrames } = useVideoConfig();

  // Giriş: alttan zıplayarak; çıkış: son 5 karede hızlı sönme.
  const enter = spring({ frame, fps, config: { damping: 14, stiffness: 220 } });
  const exit = interpolate(frame, [durationInFrames - 5, durationInFrames], [1, 0], {
    extrapolateLeft: "clamp",
    extrapolateRight: "clamp",
  });
  const y = interpolate(enter, [0, 1], [60, 0]);
  const scale = interpolate(enter, [0, 1], [0.85, 1]);

  return (
    <AbsoluteFill
      style={{
        justifyContent: position === "center" ? "center" : "flex-end",
        alignItems: "center",
        paddingBottom: position === "bottom" ? 120 : 0,
      }}
    >
      <div
        style={{
          fontFamily: FONT,
          fontWeight: 700,
          fontSize: size,
          color: accent,
          letterSpacing: 2,
          textAlign: "center",
          lineHeight: 1.05,
          textShadow: `${outline(6, "#14101e")}, 0 12px 0 rgba(0,0,0,0.45)`,
          opacity: exit,
          transform: `translateY(${y}px) scale(${scale})`,
          whiteSpace: "pre-line",
        }}
      >
        {text}
      </div>
    </AbsoluteFill>
  );
};

import { Audio, Video } from "@remotion/media";
import React from "react";
import {
  AbsoluteFill,
  Img,
  interpolate,
  Sequence,
  spring,
  staticFile,
  useCurrentFrame,
  useVideoConfig,
} from "remotion";
import { Caption, FONT } from "./Caption";

// WordRoyale — 30 sn Steam fragmanı. Görüntüler oyunun kendisinden: Unity'de TrailerDirector ile kaydedildi
// (Recordings/Trailer → public/clips). Tüm kareler 30 fps; "src" değerleri klibin kendi kare numarasıdır.

type Shot = {
  name: string;
  clip: string;
  src: number; // klipte başlangıç karesi
  len: number; // kare sayısı
  zoom?: number; // hafif yakınlaşma (genel bakış çekimlerinde aksiyonu büyütür)
  origin?: string; // yakınlaşma merkezi (CSS transform-origin)
};

type Line = { text: string; at: number; len: number; accent?: string };

const SHOTS: Shot[] = [
  { name: "20 oyuncu", clip: "opening", src: 20, len: 90, zoom: 1.08 },
  { name: "Zar seni seçer, yazarsın", clip: "typing", src: 30, len: 120, zoom: 1.15, origin: "50% 40%" },
  { name: "Harfler uçar", clip: "typing", src: 152, len: 30, zoom: 1.2, origin: "40% 50%" },
  { name: "T-Rex canlanır", clip: "typing", src: 235, len: 120, zoom: 1.12, origin: "95% 60%" },
  { name: "Hortum", clip: "chaos", src: 145, len: 50, zoom: 1.25, origin: "30% 60%" },
  { name: "Tank", clip: "chaos", src: 240, len: 50, zoom: 1.25, origin: "45% 70%" },
  { name: "Yeti", clip: "chaos", src: 285, len: 50, zoom: 1.25, origin: "75% 45%" },
  { name: "Atom bombası: sığınağa koşu", clip: "nuke", src: 40, len: 90, zoom: 1.35, origin: "50% 55%" },
  { name: "Atom bombası: patlama", clip: "nuke", src: 262, len: 60, zoom: 1.45, origin: "50% 65%" },
  { name: "Son iki oyuncu", clip: "finale", src: 230, len: 90, zoom: 1.5, origin: "30% 40%" },
  { name: "Kazandın", clip: "finale", src: 440, len: 45, zoom: 2.4, origin: "50% 0%" },
];

// Her çekimin fragmandaki başlangıcı (art arda).
const STARTS = SHOTS.reduce<number[]>((acc, s, i) => {
  acc.push(i === 0 ? 0 : acc[i - 1] + SHOTS[i - 1].len);
  return acc;
}, []);
const GAMEPLAY_END = STARTS[STARTS.length - 1] + SHOTS[SHOTS.length - 1].len; // 795
export const TRAILER_FRAMES = 900;
const startOf = (name: string) => STARTS[SHOTS.findIndex((s) => s.name === name)];

const GOLD = "#ffd23f";
const RED = "#ff5a4e";

const LINES: Line[] = [
  { text: "20 PLAYERS.", at: 0, len: 45 },
  { text: "ONE WINNER.", at: 45, len: 45, accent: GOLD },
  { text: "THE DICE PICKS YOU...", at: startOf("Zar seni seçer, yazarsın"), len: 60 },
  { text: "TYPE ANY WORD.", at: startOf("Zar seni seçer, yazarsın") + 60, len: 90, accent: GOLD },
  { text: "IT COMES TO LIFE.", at: startOf("T-Rex canlanır") + 10, len: 110 },
  { text: "TORNADO.", at: startOf("Hortum"), len: 50 },
  { text: "TANK.", at: startOf("Tank"), len: 50 },
  { text: "YETI.", at: startOf("Yeti"), len: 50 },
  { text: "DISASTER STRIKES...", at: startOf("Atom bombası: sığınağa koşu"), len: 90, accent: RED },
  { text: "ONLY THE SHELTERED SURVIVE.", at: startOf("Atom bombası: patlama"), len: 60 },
  { text: "LAST ONE STANDING WINS.", at: startOf("Son iki oyuncu"), len: 90, accent: GOLD },
];

const ShotView: React.FC<{ shot: Shot }> = ({ shot }) => {
  const frame = useCurrentFrame();
  // Her çekim boyunca yavaşça biraz daha yakınlaşır (canlı his).
  const base = shot.zoom ?? 1;
  const scale = interpolate(frame, [0, shot.len], [base, base * 1.04]);
  return (
    <AbsoluteFill style={{ overflow: "hidden", backgroundColor: "#14101e" }}>
      <AbsoluteFill style={{ transform: `scale(${scale})`, transformOrigin: shot.origin ?? "50% 50%" }}>
        <Video
          src={staticFile(`clips/${shot.clip}.mp4`)}
          trimBefore={shot.src}
          muted
          style={{ width: "100%", height: "100%", imageRendering: "pixelated" }}
        />
      </AbsoluteFill>
    </AbsoluteFill>
  );
};

// Kesmelerde kısa beyaz parlama: tempo ve vuruş hissi.
const CutFlash: React.FC = () => {
  const frame = useCurrentFrame();
  const opacity = interpolate(frame, [0, 4], [0.55, 0], { extrapolateRight: "clamp" });
  return <AbsoluteFill style={{ backgroundColor: "white", opacity }} />;
};

const EndCard: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const pop = spring({ frame, fps, config: { damping: 11, stiffness: 160 } });
  const sub = spring({ frame: frame - 18, fps, config: { damping: 14 } });
  const fadeIn = interpolate(frame, [0, 6], [1, 0], { extrapolateRight: "clamp" });
  return (
    <AbsoluteFill style={{ backgroundColor: "#14101e" }}>
      <Img
        src={staticFile("img/library_hero.png")}
        style={{
          position: "absolute",
          height: "100%",
          left: "50%",
          transform: `translateX(-50%) scale(${interpolate(frame, [0, 105], [1.05, 1.12])})`,
          imageRendering: "pixelated",
          filter: "brightness(0.45) saturate(1.1)",
        }}
      />
      <AbsoluteFill style={{ justifyContent: "center", alignItems: "center" }}>
        <Img
          src={staticFile("img/logo.png")}
          style={{
            width: 1280,
            marginTop: -120,
            imageRendering: "pixelated",
            transform: `scale(${interpolate(pop, [0, 1], [0.6, 1])})`,
            opacity: pop,
          }}
        />
        <div
          style={{
            fontFamily: FONT,
            fontWeight: 700,
            fontSize: 72,
            color: "white",
            marginTop: -150,
            letterSpacing: 3,
            textShadow: "0 6px 0 #14101e, 4px 0 0 #14101e, -4px 0 0 #14101e, 0 -4px 0 #14101e",
            opacity: sub,
            transform: `translateY(${interpolate(sub, [0, 1], [30, 0])}px)`,
          }}
        >
          WISHLIST NOW ON <span style={{ color: GOLD }}>STEAM</span>
        </div>
      </AbsoluteFill>
      <AbsoluteFill style={{ backgroundColor: "white", opacity: fadeIn }} />
    </AbsoluteFill>
  );
};

// Ses: müzik iki parça (maç → tehdit), sonda menü müziği; efektler oyunun kendi sesleri.
const Sfx: React.FC<{ at: number; file: string; volume?: number }> = ({ at, file, volume = 0.8 }) => (
  <Sequence from={Math.round(at)} durationInFrames={90} layout="none">
    <Audio src={staticFile(`audio/${file}`)} volume={volume} />
  </Sequence>
);

export const Trailer: React.FC = () => {
  const typing = startOf("Zar seni seçer, yazarsın");
  const nuke = startOf("Atom bombası: sığınağa koşu");
  const blast = startOf("Atom bombası: patlama");
  const win = startOf("Kazandın");

  return (
    <AbsoluteFill style={{ backgroundColor: "#14101e" }}>
      {SHOTS.map((shot, i) => (
        <Sequence key={shot.name} name={shot.name} from={STARTS[i]} durationInFrames={shot.len}>
          <ShotView shot={shot} />
          {i > 0 && <CutFlash />}
        </Sequence>
      ))}

      {LINES.map((line) => (
        <Sequence key={line.text} name={`Yazı: ${line.text}`} from={line.at} durationInFrames={line.len}>
          <Caption text={line.text} accent={line.accent} />
        </Sequence>
      ))}

      <Sequence name="Son kart" from={GAMEPLAY_END}>
        <EndCard />
      </Sequence>

      {/* Müzik */}
      <Sequence name="Müzik: maç" from={0} durationInFrames={nuke + 6}>
        <Audio
          src={staticFile("audio/music_match.wav")}
          volume={(f) => interpolate(f, [0, 8, nuke - 6, nuke + 6], [0, 0.55, 0.55, 0], { extrapolateRight: "clamp" })}
        />
      </Sequence>
      <Sequence name="Müzik: tehdit" from={nuke} durationInFrames={GAMEPLAY_END - nuke + 10}>
        <Audio
          src={staticFile("audio/music_threat.wav")}
          volume={(f) => interpolate(f, [0, 6, GAMEPLAY_END - nuke - 10, GAMEPLAY_END - nuke + 10], [0, 0.6, 0.6, 0], { extrapolateRight: "clamp" })}
        />
      </Sequence>
      <Sequence name="Müzik: son kart" from={GAMEPLAY_END}>
        <Audio
          src={staticFile("audio/music_menu.wav")}
          volume={(f) => interpolate(f, [0, 10, 90, 105], [0, 0.5, 0.5, 0], { extrapolateRight: "clamp" })}
        />
      </Sequence>

      {/* Efektler (zamanlar klipteki olaylara göre) */}
      <Sfx at={typing} file="sfx_dice_roll.wav" volume={0.6} />
      <Sfx at={typing + 28} file="sfx_dice_land.ogg" />
      {Array.from({ length: 8 }, (_, i) => (
        <Sfx key={i} at={typing + (108 - 30) + i * 3.3} file="sfx_key.wav" volume={0.5} />
      ))}
      <Sfx at={typing + (148 - 30)} file="sfx_word_ok.ogg" />
      <Sfx at={startOf("T-Rex canlanır") + 5} file="sfx_spawn.ogg" />
      <Sfx at={startOf("Hortum")} file="sfx_spawn.ogg" volume={0.6} />
      <Sfx at={startOf("Tank")} file="sfx_explosion.wav" volume={0.5} />
      <Sfx at={startOf("Yeti")} file="sfx_spawn.ogg" volume={0.6} />
      <Sfx at={nuke} file="sfx_siren.ogg" volume={0.6} />
      <Sfx at={blast + (278 - 262)} file="sfx_explosion.wav" volume={1} />
      <Sfx at={win} file="sfx_victory.ogg" volume={0.9} />
      <Sfx at={GAMEPLAY_END + 2} file="sfx_dice_land.ogg" volume={0.9} />
    </AbsoluteFill>
  );
};

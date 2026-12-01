import { Composition } from "remotion";
import { Trailer, TRAILER_FRAMES } from "./Trailer";

export const MyComposition = () => {
  return (
    <Composition
      id="WordRoyaleTrailer"
      component={Trailer}
      durationInFrames={TRAILER_FRAMES}
      fps={30}
      width={1920}
      height={1080}
    />
  );
};

/**
 * The server's undo window (D-44). The countdown starts when the answer arrives, by the phone's clock, because the
 * two clocks can differ. The server still decides: a late undo gets a 400.
 */
export const undoSeconds = 30

/** From a deadline and not by counting down, so it is right after the app was closed to the background for a while. */
export const secondsLeft = (deadline: number, now: number) => Math.max(0, Math.ceil((deadline - now) / 1000))

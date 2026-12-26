// Names and numbers that more than one part of the game needs.
export const VERSION = 2;                    // raise this whenever the messages or the maps change, so that old and new games never mix
export const GAME = 'PROBOSCIS WAR';
export const TEAMS = [{ name: 'Red', long: 'Red Noses', color: '#d2352b', dark: '#6d1712', light: '#ff8d7e' }, { name: 'Blue', long: 'Blue Noses', color: '#2c66d6', dark: '#142f6d', light: '#8fb8ff' }];
export const NEUTRAL = '#d9d3c2';
export const SEATS = 16;                     // players in one battle. Online they are all people; in training the computer plays the others
export const PLAY = { health: 100, regenAfter: 6, regen: 16, respawn: 6, protect: 2.5, headshot: 1.8 };

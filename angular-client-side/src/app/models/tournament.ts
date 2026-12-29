import type { Message } from './message';
import type { Team } from './team';

export type State = 'PUBLISHED' | 'NOT_PUBLISHED' | 'CANCELED' | 'SOON' | 'ONLINE' | 'CLOSED';

export type TournamentFormat = 'SINGLE_ELIMINATION' | 'ROUND_ROBIN';

export const FORMAT_LABELS: Record<TournamentFormat, string> = {
  SINGLE_ELIMINATION: 'Single elimination',
  ROUND_ROBIN: 'Round robin',
};

export type Tournament = {
  tournamentId: number;
  numberOfTeams: number;
  maxTeams: number;
  name: string;
  state: State;
  format: TournamentFormat;
  creatorNickname: string;
  stages: Team[];
  rank: string;
  date: Date | string;
  region: string;
  finalWinner: string;
  description: string;
  prize: number;
  poster: string;
  chat: Message[];
};

export const tournamentFields = () => [
  {
    id: 'name',
    name: 'name',
    type: 'text',
    placeholder: 'Enter tournament name',
    iconLabel: 'category icon',
    icon: 'category',
  },
  {
    id: 'nTeams',
    name: 'nTeams',
    type: 'number',
    placeholder: 'Enter the number of teams',
    iconLabel: 'group icon',
    icon: 'group',
  },
  {
    id: 'date',
    name: 'date',
    type: 'datetime-local',
    placeholder: 'Enter tournament date',
    iconLabel: 'today icon',
    icon: 'today',
  },
];

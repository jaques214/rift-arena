import { type ComponentFixture, TestBed } from '@angular/core/testing';
import type { Match, MatchSide } from '@models/match';

import { type MatchResult, RoundScheduleComponent } from './round-schedule.component';

const team = (tag: string) => ({ teamId: 1, name: `Team ${tag}`, tag });
const match = (
  matchId: number,
  round: number,
  a: string,
  b: string,
  winner: MatchSide | null = null,
  isPlayoff = false,
): Match => ({ matchId, round, isPlayoff, teamA: team(a), teamB: team(b), winner });

describe('RoundScheduleComponent', () => {
  let fixture: ComponentFixture<RoundScheduleComponent>;
  let element: HTMLElement;

  beforeEach(() => {
    fixture = TestBed.createComponent(RoundScheduleComponent);
    element = fixture.nativeElement;
    fixture.componentRef.setInput('matches', [
      match(1, 1, 'BBB', 'CCC', 'A'),
      match(2, 2, 'AAA', 'CCC'),
      match(3, 3, 'AAA', 'BBB'),
      match(4, 4, 'AAA', 'BBB', null, true),
    ]);
    fixture.detectChanges();
  });

  it('should group matches by round and show who rests, except in playoffs', () => {
    const rounds = Array.from(element.querySelectorAll('.round'));

    expect(rounds.map((r) => r.querySelector('h4')?.textContent)).toEqual([
      'Round 1',
      'Round 2',
      'Round 3',
      'Playoff round 1',
    ]);
    expect(rounds.map((r) => r.querySelector('.rest')?.textContent)).toEqual([
      'Team AAA rests',
      'Team BBB rests',
      'Team CCC rests',
      undefined,
    ]);
  });

  it('should be read-only by default and mark winners', () => {
    expect(element.querySelector('button')).toBeNull();
    expect(element.querySelectorAll('.winner').length).toBe(1);
    expect(element.querySelector('.winner')?.textContent).toContain('BBB');
  });

  it('should emit a picked winner, unless it already is the winner', () => {
    const picked: MatchResult[] = [];
    fixture.componentInstance.resultPicked.subscribe((r) => picked.push(r));
    fixture.componentRef.setInput('editable', true);
    fixture.detectChanges();

    const [winner, loser] = Array.from(element.querySelectorAll<HTMLButtonElement>('button.team'));
    winner.click();
    expect(picked).toEqual([]);

    loser.click();
    expect(picked.map((r) => [r.match.matchId, r.winner])).toEqual([[1, 'B']]);
  });
});

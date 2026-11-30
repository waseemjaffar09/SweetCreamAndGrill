import type {Schedule} from '../../../core/models/contracts';

export type Weekly = Schedule['weekly'][number];
export const weekdays = [1,2,3,4,5,6,0] as const;
export const dayNames = ['Sunday','Monday','Tuesday','Wednesday','Thursday','Friday','Saturday'];
const daySeconds = 86400;
function seconds(value: string|null): number {
  if (!value || !/^(?:[01]\d|2[0-3]):[0-5]\d(?::[0-5]\d(?:\.0+)?)?$/.test(value)) return NaN;
  const [h,m,s='0'] = value.split(':');
  return Number(h)*3600 + Number(m)*60 + Number(s);
}
export function overnight(start:string|null,end:string|null){return seconds(end)<seconds(start);}
export function weekProblem(rows:Weekly[]):string {
  const spans:{start:number;end:number;label:string}[]=[];
  for(const row of rows){
    const label=dayNames[row.dayOfWeek];
    const a=row.isClosed?0:seconds(row.openingTime), b=row.isClosed?daySeconds:seconds(row.closingTime);
    if(!Number.isFinite(a)||!Number.isFinite(b)||a===b)return `${label}: enter two different opening and closing times.`;
    const start=row.dayOfWeek*daySeconds+a, end=row.dayOfWeek*daySeconds+b+(b<a?daySeconds:0);
    for(const offset of [0,7*daySeconds])spans.push({start:start+offset,end:end+offset,label});
  }
  spans.sort((a,b)=>a.start-b.start);
  for(let i=1;i<spans.length;i++)if(spans[i].start<spans[i-1].end)return `${spans[i].label}: overlapping periods or an overnight period entering a closed day. Adjust the weekly draft before saving.`;
  return '';
}

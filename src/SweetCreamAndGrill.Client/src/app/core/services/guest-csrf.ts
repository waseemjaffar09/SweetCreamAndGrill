import {Injectable} from '@angular/core';
import {Observable,catchError,shareReplay,throwError} from 'rxjs';

// A guest token belongs to this page's antiforgery cookie. Never persist it or replay a write.
@Injectable({providedIn:'root'})
export class GuestCsrf {
  private cached?:Observable<{requestToken:string}>;
  clear(){this.cached=undefined;}
  get(fetch:()=>Observable<{requestToken:string}>){
    return this.cached??=fetch().pipe(catchError(error=>{this.clear();return throwError(()=>error);}),shareReplay({bufferSize:1,refCount:false}));
  }
}
